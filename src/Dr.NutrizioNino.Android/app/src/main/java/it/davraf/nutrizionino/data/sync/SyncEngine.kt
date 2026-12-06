package it.davraf.nutrizionino.data.sync

import android.util.Log
import androidx.room.withTransaction
import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.SyncKeys
import it.davraf.nutrizionino.data.db.AppDatabase
import it.davraf.nutrizionino.data.db.BrandEntity
import it.davraf.nutrizionino.data.db.DiaryEntryEntity
import it.davraf.nutrizionino.data.db.FoodEntity
import it.davraf.nutrizionino.data.db.FoodNutrientEntity
import it.davraf.nutrizionino.data.db.NutrientEntity
import it.davraf.nutrizionino.data.db.RecipeEntity
import it.davraf.nutrizionino.data.db.RecipeIngredientEntity
import it.davraf.nutrizionino.data.db.RecipeNutrientEntity
import it.davraf.nutrizionino.data.db.SectionEntity
import it.davraf.nutrizionino.data.db.SyncStateEntity
import it.davraf.nutrizionino.data.db.UnitEntity
import it.davraf.nutrizionino.domain.SectionPicker
import it.davraf.nutrizionino.data.remote.ApiResult
import it.davraf.nutrizionino.data.remote.DiaryChangeDto
import it.davraf.nutrizionino.data.remote.DiaryEntryDto
import it.davraf.nutrizionino.data.remote.FoodDto
import it.davraf.nutrizionino.data.remote.PageDto
import it.davraf.nutrizionino.data.remote.PushResultDto
import it.davraf.nutrizionino.data.remote.RecipeCreateDto
import it.davraf.nutrizionino.data.remote.RecipeDto
import it.davraf.nutrizionino.data.remote.RecipeIngredientDto
import it.davraf.nutrizionino.data.remote.SyncApi
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock

enum class SyncStatus { Ok, Unauthorized, Unreachable, Error }

/** Esito di una sincronizzazione completa. */
data class SyncReport(
    val status: SyncStatus,
    val diarySent: Int = 0,
    val recipesSent: Int = 0,
) {
    /** Messaggio breve per la sincronizzazione manuale. */
    fun userMessage(): String = when (status) {
        SyncStatus.Ok -> {
            val parts = buildList {
                if (diarySent > 0) add(if (diarySent == 1) "1 pasto inviato" else "$diarySent pasti inviati")
                if (recipesSent > 0) add(if (recipesSent == 1) "1 ricetta inviata" else "$recipesSent ricette inviate")
            }
            if (parts.isEmpty()) "Sincronizzato: tutto aggiornato" else "Sincronizzato: ${parts.joinToString(", ")}"
        }
        SyncStatus.Unauthorized -> "Token non valido o revocato"
        SyncStatus.Unreachable -> "PC non raggiungibile: riproverò più tardi"
        SyncStatus.Error -> "Il PC ha risposto in modo inatteso: riproverò più tardi"
    }
}

/**
 * Sincronizzazione offline-first. Ordine: push diario, push ricette, pull lookups, foods, recipes, diary.
 * Un solo giro alla volta (mutex). PC irraggiungibile o 401 fermano il giro senza perdere nulla.
 */
class SyncEngine(
    private val db: AppDatabase,
    private val api: SyncApi,
    private val clock: () -> Long = System::currentTimeMillis,
) {
    private val mutex = Mutex()
    private val diaryDao = db.diaryDao()
    private val recipeDao = db.recipeDao()
    private val foodDao = db.foodDao()
    private val lookupDao = db.lookupDao()
    private val stateDao = db.syncStateDao()

    /** Esegue [block] quando nessun giro di sincronizzazione è in corso (stesso mutex di [run]). */
    suspend fun <T> exclusive(block: suspend () -> T): T = mutex.withLock { block() }

    suspend fun run(): SyncReport = mutex.withLock {
        stateDao.put(SyncStateEntity(SyncKeys.LAST_ATTEMPT, clock().toString()))
        val counters = Counters()
        val status = try {
            doRun(counters)
        } catch (e: Exception) {
            if (e is kotlinx.coroutines.CancellationException) throw e
            SyncStatus.Error
        }
        stateDao.put(SyncStateEntity(SyncKeys.LAST_STATUS, statusKey(status)))
        if (status == SyncStatus.Ok) stateDao.put(SyncStateEntity(SyncKeys.LAST_SUCCESS, clock().toString()))
        SyncReport(status, counters.diarySent, counters.recipesSent)
    }

    private class Counters(var diarySent: Int = 0, var recipesSent: Int = 0)

    private class StepFailed(val status: SyncStatus) : Exception()

    private suspend fun doRun(counters: Counters): SyncStatus = try {
        pushDiary(counters)
        pushRecipes(counters)
        pullLookups()
        pullFoods()
        pullRecipes()
        pullDiary()
        SyncStatus.Ok
    } catch (e: StepFailed) {
        e.status
    }

    private fun <T> unwrap(result: ApiResult<T>): T = when (result) {
        is ApiResult.Success -> result.value
        ApiResult.Unauthorized -> throw StepFailed(SyncStatus.Unauthorized)
        ApiResult.Unreachable -> throw StepFailed(SyncStatus.Unreachable)
        is ApiResult.ServerError -> throw StepFailed(SyncStatus.Error)
    }

    // ---------------------------------------------------------------- push

    private suspend fun pushDiary(counters: Counters) {
        while (true) {
            val batch = diaryDao.pending(Config.MAX_PUSH_BATCH)
            if (batch.isEmpty()) return
            val result = unwrap(api.pushDiary(batch.map(::toChange)))
            val byId = result.results.associateBy { it.id.lowercase() }
            var progressed = false
            for (entry in batch) {
                val item = byId[entry.id.lowercase()] ?: continue
                val disposition = PushOutcomeMapper.map(item.status, item.error)
                if (!disposition.clearPending) continue
                progressed = true
                val rows = if (entry.isDeleted) {
                    diaryDao.deleteIfUnchanged(entry.id, entry.modifiedAt)
                } else {
                    diaryDao.clearPending(entry.id, entry.modifiedAt, disposition.error)
                }
                if (disposition.needsRefetch) stateDao.remove(SyncKeys.DIARY_SINCE)
                // Conta solo le voci davvero tolte dall'outbox (una modifica arrivata nel frattempo resta da inviare).
                if (rows > 0) counters.diarySent++
            }
            // Nessun esito utile: si esce per non girare a vuoto (le voci restano in outbox).
            if (!progressed) return
        }
    }

    private fun toChange(e: DiaryEntryEntity) = DiaryChangeDto(
        id = e.id,
        eatenAt = Timestamps.formatOffset(e.eatenAtMillis, e.offsetSeconds),
        sectionId = e.sectionId,
        foodId = e.foodId,
        foodName = e.foodName.ifBlank { null },
        grams = e.grams,
        isDeleted = e.isDeleted,
        modifiedAt = Timestamps.formatUtc(e.modifiedAt),
    )

    private suspend fun pushRecipes(counters: Counters) {
        while (true) {
            val batch = recipeDao.pending(Config.MAX_PUSH_BATCH)
            if (batch.isEmpty()) return
            val creates = batch.map { recipe ->
                RecipeCreateDto(
                    id = recipe.id,
                    name = recipe.name,
                    ingredients = recipeDao.ingredients(recipe.id).map { RecipeIngredientDto(it.foodId, it.grams) },
                )
            }
            val result = unwrap(api.pushRecipes(creates))
            val byId = result.results.associateBy { it.id.lowercase() }
            var progressed = false
            for (recipe in batch) {
                val item = byId[recipe.id.lowercase()] ?: continue
                val disposition = PushOutcomeMapper.map(item.status, item.error)
                if (!disposition.clearPending) continue
                progressed = true
                val rows = recipeDao.clearPending(recipe.id, recipe.updatedAt, disposition.error)
                if (rows > 0) counters.recipesSent++
            }
            if (!progressed) return
        }
    }

    // ---------------------------------------------------------------- pull

    private suspend fun pullLookups() {
        val lookups = unwrap(api.lookups())
        db.withTransaction {
            lookupDao.clearSections()
            lookupDao.insertSections(lookups.sections.map { s ->
                    SectionEntity(s.id.lowercase(), s.name, s.displayOrder, SectionPicker.parseStartSeconds(s.startTime))
                })
            lookupDao.clearUnits()
            lookupDao.insertUnits(lookups.units.map { UnitEntity(it.id.lowercase(), it.name, it.abbreviation) })
            lookupDao.clearNutrients()
            lookupDao.insertNutrients(
                lookups.nutrients.map {
                    NutrientEntity(it.id.lowercase(), it.name, it.defaultUnitOfMeasureId?.lowercase(), it.positionOrder)
                },
            )
            lookupDao.clearBrands()
            lookupDao.insertBrands(lookups.brands.map { BrandEntity(it.id.lowercase(), it.name) })
        }
    }

    /** Scorre le pagine col cursore; il prossimo `since` è il serverTime della prima pagina, salvato solo a giro finito. */
    private suspend fun <T> pullPages(
        sinceKey: String,
        fetch: suspend (since: String?, cursor: String?) -> ApiResult<PageDto<T>>,
        apply: suspend (List<T>) -> Unit,
    ) {
        PagePuller.pull(
            since = stateDao.get(sinceKey),
            fetch = { since, cursor -> unwrap(fetch(since, cursor)) },
            apply = apply,
            saveSince = { stateDao.put(SyncStateEntity(sinceKey, it)) },
        )
    }

    /** Esegue la lettura di una riga; se i dati sono illeggibili registra tipo e id (mai il token) e fa fallire il giro. */
    private inline fun <R> readRow(kind: String, id: String, block: () -> R): R = try {
        block()
    } catch (e: Exception) {
        // Eccezione alla regola dei placeholder: android.util.Log non li supporta (nessun logging strutturato).
        // Messaggio fisso + coppie chiave=valore; mai il token.
        Log.w(TAG, "Riga illeggibile: tipo=$kind id=$id (${e.javaClass.simpleName})")
        throw e
    }

    private suspend fun pullFoods() = pullPages(SyncKeys.FOODS_SINCE, api::foods) { items ->
        db.withTransaction { items.forEach { applyFood(it) } }
    }

    private suspend fun applyFood(dto: FoodDto) {
        val id = dto.id.lowercase()
        val updatedAt = if (dto.isDeleted) 0L else readRow(KIND_FOOD, id) { Timestamps.parseUtcMillis(dto.updatedAt) }
        foodDao.deleteNutrientsOf(id)
        if (dto.isDeleted) {
            foodDao.deleteFood(id)
            return
        }
        foodDao.upsert(
            FoodEntity(
                id = id,
                name = dto.name,
                quantity = dto.quantity,
                unitId = dto.unitOfMeasureId.lowercase(),
                brandId = dto.brandId?.lowercase(),
                barcode = dto.barcode,
                ownerId = dto.ownerId?.lowercase(),
                updatedAt = updatedAt,
            ),
        )
        foodDao.insertNutrients(
            dto.nutrients.map { FoodNutrientEntity(id, it.nutrientId.lowercase(), it.quantity, it.unitOfMeasureId.lowercase()) },
        )
    }

    private suspend fun pullRecipes() = pullPages(SyncKeys.RECIPES_SINCE, api::recipes) { items ->
        db.withTransaction { items.forEach { applyRecipe(it) } }
    }

    private suspend fun applyRecipe(dto: RecipeDto) {
        val id = dto.id.lowercase()
        val local = recipeDao.get(id)
        when (PullRules.recipe(local?.pending, dto.isDeleted)) {
            MergeAction.Skip -> return
            MergeAction.Delete -> {
                recipeDao.deleteIngredients(id)
                recipeDao.deleteNutrients(id)
                recipeDao.delete(id)
            }
            MergeAction.Upsert -> {
                val updatedAt = readRow(KIND_RECIPE, id) { Timestamps.parseUtcMillis(dto.updatedAt) }
                recipeDao.upsert(
                    RecipeEntity(
                        id = id,
                        name = dto.name,
                        weightGrams = dto.weightGrams,
                        unitId = dto.unitOfMeasureId?.lowercase(),
                        ownerId = dto.ownerId?.lowercase(),
                        isNutritionStale = dto.isNutritionStale,
                        updatedAt = updatedAt,
                        isLocal = local?.isLocal ?: false,
                        pending = false,
                        lastError = local?.lastError,
                    ),
                )
                recipeDao.deleteIngredients(id)
                recipeDao.insertIngredients(
                    dto.ingredients.mapIndexed { i, ing -> RecipeIngredientEntity(id, i, ing.foodId.lowercase(), ing.quantityGrams) },
                )
                recipeDao.deleteNutrients(id)
                recipeDao.insertNutrients(
                    dto.nutrients.map { RecipeNutrientEntity(id, it.nutrientId.lowercase(), it.quantity, it.unitOfMeasureId.lowercase()) },
                )
            }
        }
    }

    private suspend fun pullDiary() = pullPages(SyncKeys.DIARY_SINCE, api::diary) { items ->
        db.withTransaction { items.forEach { applyDiary(it) } }
    }

    private suspend fun applyDiary(dto: DiaryEntryDto) {
        val id = dto.id.lowercase()
        val local = diaryDao.get(id)
        when (PullRules.diary(local, dto.isDeleted)) {
            MergeAction.Skip -> return
            MergeAction.Delete -> diaryDao.delete(id)
            MergeAction.Upsert -> {
                val (millis, offset) = readRow(KIND_DIARY, id) { Timestamps.parseOffset(dto.eatenAt) }
                val modifiedAt = readRow(KIND_DIARY, id) { Timestamps.parseUtcMillis(dto.updatedAt) }
                diaryDao.upsert(
                    DiaryEntryEntity(
                        id = id,
                        eatenAtMillis = millis,
                        offsetSeconds = offset,
                        sectionId = dto.sectionId?.lowercase(),
                        foodId = dto.foodId?.lowercase(),
                        foodName = dto.foodName,
                        grams = dto.grams,
                        isDeleted = false,
                        modifiedAt = modifiedAt,
                        pending = false,
                        lastError = null,
                    ),
                )
            }
        }
    }

    private fun statusKey(status: SyncStatus) = when (status) {
        SyncStatus.Ok -> SyncKeys.STATUS_OK
        SyncStatus.Unauthorized -> SyncKeys.STATUS_UNAUTHORIZED
        SyncStatus.Unreachable -> SyncKeys.STATUS_UNREACHABLE
        SyncStatus.Error -> SyncKeys.STATUS_ERROR
    }

    private companion object {
        const val TAG = "SyncEngine"
        const val KIND_FOOD = "alimento"
        const val KIND_RECIPE = "ricetta"
        const val KIND_DIARY = "diario"
    }
}
