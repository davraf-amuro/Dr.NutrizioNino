package it.davraf.nutrizionino.data

import android.content.Context
import android.content.SharedPreferences
import android.util.Log
import androidx.core.content.edit
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey
import it.davraf.nutrizionino.BuildConfig
import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.data.remote.BaseUrl
import it.davraf.nutrizionino.data.remote.ConnectionConfig
import java.security.GeneralSecurityException

/** Impostazioni di connessione: il token è cifrato con una chiave dell'Android Keystore. */
@Suppress("DEPRECATION")
class SettingsStore(private val context: Context) {
    private val prefs: SharedPreferences by lazy { openPrefs() }

    private fun openPrefs(): SharedPreferences = try {
        create()
    } catch (e: GeneralSecurityException) {
        Log.w(TAG, "Preferenze cifrate non leggibili, le ricreo: ${e.javaClass.simpleName}")
        context.deleteSharedPreferences(Config.SECURE_PREFS_NAME)
        create()
    }

    private fun create(): SharedPreferences {
        val masterKey = MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build()
        return EncryptedSharedPreferences.create(
            context,
            Config.SECURE_PREFS_NAME,
            masterKey,
            EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
            EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM,
        )
    }

    /** Indirizzo del PC; senza un valore salvato vale quello preimpostato nella build (gradle.properties). */
    var baseUrl: String
        get() = BaseUrl.orDefault(prefs.getString(KEY_URL, null), BuildConfig.DEFAULT_SERVER_URL)
        set(value) = prefs.edit { putString(KEY_URL, BaseUrl.normalize(value)) }

    var token: String
        get() = prefs.getString(KEY_TOKEN, "").orEmpty()
        set(value) = prefs.edit { putString(KEY_TOKEN, value.trim()) }

    /** Configurazione di connessione, o null se indirizzo/token non sono impostati. */
    fun connection(): ConnectionConfig? {
        val url = baseUrl
        val key = token
        return if (url.isBlank() || key.isBlank()) null else ConnectionConfig(url, key)
    }

    private companion object {
        const val TAG = "SettingsStore"
        const val KEY_URL = "baseUrl"
        const val KEY_TOKEN = "token"
    }
}
