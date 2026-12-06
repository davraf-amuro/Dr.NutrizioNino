package it.davraf.nutrizionino.data.remote

import android.util.Log
import it.davraf.nutrizionino.ApiContract
import it.davraf.nutrizionino.Config
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import kotlinx.serialization.SerializationException
import kotlinx.serialization.KSerializer
import okhttp3.HttpUrl.Companion.toHttpUrlOrNull
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import java.io.IOException
import java.util.concurrent.TimeUnit

/** Indirizzo del PC e token del dispositivo. Il token non va mai loggato. */
data class ConnectionConfig(val baseUrl: String, val token: String)

sealed interface ApiResult<out T> {
    data class Success<T>(val value: T) : ApiResult<T>
    /** 401: token mancante, errato o revocato. */
    data object Unauthorized : ApiResult<Nothing>
    /** PC spento, rete assente o indirizzo non valido. */
    data object Unreachable : ApiResult<Nothing>
    data class ServerError(val code: Int) : ApiResult<Nothing>
}

interface SyncApi {
    suspend fun lookups(): ApiResult<LookupsDto>
    suspend fun foods(since: String?, cursor: String?): ApiResult<PageDto<FoodDto>>
    suspend fun recipes(since: String?, cursor: String?): ApiResult<PageDto<RecipeDto>>
    suspend fun diary(since: String?, cursor: String?): ApiResult<PageDto<DiaryEntryDto>>
    suspend fun pushDiary(changes: List<DiaryChangeDto>): ApiResult<PushResultDto>
    suspend fun pushRecipes(recipes: List<RecipeCreateDto>): ApiResult<PushResultDto>
}

object BaseUrl {
    /** Normalizza l'indirizzo digitato: spazi, schema http:// di default, niente "/" finale. */
    fun normalize(input: String): String {
        val trimmed = input.trim().trimEnd('/')
        if (trimmed.isEmpty()) return ""
        return if (trimmed.contains("://")) trimmed else "http://$trimmed"
    }

    /** Indirizzo salvato, oppure quello predefinito della build se non ne è stato salvato nessuno. */
    fun orDefault(saved: String?, default: String): String =
        normalize(saved.orEmpty()).ifEmpty { normalize(default) }
}

/** Client HTTP del contratto di sincronizzazione. Non logga mai il token né i contenuti. */
class HttpSyncApi(
    private val configProvider: () -> ConnectionConfig?,
    private val http: OkHttpClient = defaultHttpClient(),
) : SyncApi {

    override suspend fun lookups() = get(ApiContract.PATH_LOOKUPS, null, null, LookupsDto.serializer())

    override suspend fun foods(since: String?, cursor: String?) =
        get(ApiContract.PATH_FOODS, since, cursor, PageDto.serializer(FoodDto.serializer()))

    override suspend fun recipes(since: String?, cursor: String?) =
        get(ApiContract.PATH_RECIPES, since, cursor, PageDto.serializer(RecipeDto.serializer()))

    override suspend fun diary(since: String?, cursor: String?) =
        get(ApiContract.PATH_DIARY, since, cursor, PageDto.serializer(DiaryEntryDto.serializer()))

    override suspend fun pushDiary(changes: List<DiaryChangeDto>): ApiResult<PushResultDto> {
        val body = AppJson.encodeToString(DiaryPushRequest.serializer(), DiaryPushRequest(changes))
        return post(ApiContract.PATH_DIARY, body, PushResultDto.serializer())
    }

    override suspend fun pushRecipes(recipes: List<RecipeCreateDto>): ApiResult<PushResultDto> {
        val body = AppJson.encodeToString(RecipePushRequest.serializer(), RecipePushRequest(recipes))
        return post(ApiContract.PATH_RECIPES, body, PushResultDto.serializer())
    }

    private suspend fun <T> get(path: String, since: String?, cursor: String?, serializer: KSerializer<T>): ApiResult<T> =
        execute(serializer) { config ->
            val url = buildUrl(config, path)?.newBuilder()?.apply {
                if (since != null) addQueryParameter(ApiContract.QUERY_SINCE, since)
                if (cursor != null) addQueryParameter(ApiContract.QUERY_CURSOR, cursor)
            }?.build() ?: return@execute null
            Request.Builder().url(url).header(ApiContract.HEADER_DEVICE_KEY, config.token).get().build()
        }

    private suspend fun <T> post(path: String, json: String, serializer: KSerializer<T>): ApiResult<T> =
        execute(serializer) { config ->
            val url = buildUrl(config, path) ?: return@execute null
            Request.Builder()
                .url(url)
                .header(ApiContract.HEADER_DEVICE_KEY, config.token)
                .post(json.toRequestBody(JSON_MEDIA_TYPE))
                .build()
        }

    private fun buildUrl(config: ConnectionConfig, path: String) =
        "${BaseUrl.normalize(config.baseUrl)}/${ApiContract.PATH_BASE}/$path".toHttpUrlOrNull()

    private suspend fun <T> execute(serializer: KSerializer<T>, build: (ConnectionConfig) -> Request?): ApiResult<T> =
        withContext(Dispatchers.IO) {
            val config = configProvider() ?: return@withContext ApiResult.Unreachable
            val request = try {
                build(config)
            } catch (_: IllegalArgumentException) {
                null
            } ?: return@withContext ApiResult.Unreachable
            try {
                http.newCall(request).execute().use { response ->
                    when {
                        response.isSuccessful ->
                            ApiResult.Success(AppJson.decodeFromString(serializer, response.body.string()))
                        response.code == 401 -> ApiResult.Unauthorized
                        else -> ApiResult.ServerError(response.code)
                    }
                }
            } catch (e: IOException) {
                Log.i(TAG, "Richiesta non riuscita: ${e.javaClass.simpleName}")
                ApiResult.Unreachable
            } catch (e: SerializationException) {
                Log.w(TAG, "Risposta non valida")
                ApiResult.ServerError(0)
            }
        }

    companion object {
        private const val TAG = "SyncApi"
        private val JSON_MEDIA_TYPE = "application/json; charset=utf-8".toMediaType()

        fun defaultHttpClient(): OkHttpClient = OkHttpClient.Builder()
            .connectTimeout(Config.CONNECT_TIMEOUT_SECONDS, TimeUnit.SECONDS)
            .callTimeout(Config.CALL_TIMEOUT_SECONDS, TimeUnit.SECONDS)
            .build()
    }
}
