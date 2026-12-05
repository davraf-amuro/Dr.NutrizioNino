package it.davraf.nutrizionino.ui.settings

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import it.davraf.nutrizionino.BuildConfig
import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.data.remote.BaseUrl
import it.davraf.nutrizionino.SyncKeys
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.SettingsStore
import it.davraf.nutrizionino.data.SyncStatusInfo
import it.davraf.nutrizionino.data.remote.ApiResult
import it.davraf.nutrizionino.data.remote.SyncApi
import it.davraf.nutrizionino.data.sync.SyncEngine
import it.davraf.nutrizionino.ui.components.SyncStatusLine
import it.davraf.nutrizionino.ui.components.containerViewModel
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch

data class SettingsUi(
    val url: String = "",
    val token: String = "",
    val showToken: Boolean = false,
    val busy: Boolean = false,
    val message: String? = null,
)

class SettingsViewModel(
    private val settings: SettingsStore,
    private val api: SyncApi,
    private val engine: SyncEngine,
    repo: AppRepository,
) : ViewModel() {
    private val _ui = MutableStateFlow(SettingsUi(url = settings.baseUrl, token = settings.token))
    val ui: StateFlow<SettingsUi> = _ui

    val syncStatus: StateFlow<SyncStatusInfo> = repo.observeSyncStatus()
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), SyncStatusInfo(0, null, null))

    fun setUrl(v: String) { _ui.value = _ui.value.copy(url = v, message = null) }
    fun setToken(v: String) { _ui.value = _ui.value.copy(token = v, message = null) }
    fun toggleToken() { _ui.value = _ui.value.copy(showToken = !_ui.value.showToken) }

    /** Rimette nel campo l'indirizzo preimpostato nella build; si salva con "Salva" o "Prova connessione". */
    fun resetUrl() {
        _ui.value = _ui.value.copy(url = BaseUrl.normalize(BuildConfig.DEFAULT_SERVER_URL), message = null)
    }

    private fun persist() {
        settings.baseUrl = _ui.value.url
        settings.token = _ui.value.token
        _ui.value = _ui.value.copy(url = settings.baseUrl, token = settings.token)
    }

    fun save() {
        persist()
        _ui.value = _ui.value.copy(message = "Impostazioni salvate")
    }

    fun testConnection() {
        persist()
        launchBusy {
            when (val r = api.lookups()) {
                is ApiResult.Success -> "Connessione riuscita"
                ApiResult.Unauthorized -> "Token non valido o revocato"
                ApiResult.Unreachable -> "PC non raggiungibile: controlla l'indirizzo e che sia acceso"
                is ApiResult.ServerError -> "Il PC ha risposto con un errore (${r.code})"
            }
        }
    }

    fun syncNow() {
        persist()
        launchBusy { engine.run().userMessage() }
    }

    private fun launchBusy(block: suspend () -> String) {
        _ui.value = _ui.value.copy(busy = true, message = null)
        viewModelScope.launch {
            val message = block()
            _ui.value = _ui.value.copy(busy = false, message = message)
        }
    }
}

@Composable
fun SettingsScreen(contentPadding: PaddingValues) {
    val vm = containerViewModel { SettingsViewModel(it.settings, it.api, it.syncEngine, it.repository) }
    val ui by vm.ui.collectAsStateWithLifecycle()
    val sync by vm.syncStatus.collectAsStateWithLifecycle()

    Column(
        Modifier.fillMaxSize().padding(contentPadding).verticalScroll(rememberScrollState()).padding(16.dp),
        verticalArrangement = Arrangement.spacedBy(12.dp),
    ) {
        Text("Collegamento al PC", style = MaterialTheme.typography.titleLarge)
        Text(
            "Indirizzo del PC nella rete di casa e token generato nella pagina profilo dell'app web.",
            style = MaterialTheme.typography.bodyMedium,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
        OutlinedTextField(
            value = ui.url,
            onValueChange = vm::setUrl,
            label = { Text("Indirizzo del PC") },
            placeholder = { Text(Config.ADDRESS_HINT) },
            singleLine = true,
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Uri),
            modifier = Modifier.fillMaxWidth(),
        )
        TextButton(onClick = vm::resetUrl, enabled = !ui.busy, modifier = Modifier.heightIn(min = 48.dp)) {
            Text("Ripristina indirizzo predefinito")
        }
        OutlinedTextField(
            value = ui.token,
            onValueChange = vm::setToken,
            label = { Text("Token del dispositivo") },
            singleLine = true,
            visualTransformation = if (ui.showToken) VisualTransformation.None else PasswordVisualTransformation(),
            keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Password),
            modifier = Modifier.fillMaxWidth(),
        )
        TextButton(onClick = vm::toggleToken, modifier = Modifier.heightIn(min = 48.dp)) {
            Text(if (ui.showToken) "Nascondi token" else "Mostra token")
        }
        Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            OutlinedButton(onClick = vm::save, enabled = !ui.busy, modifier = Modifier.heightIn(min = 48.dp)) { Text("Salva") }
            OutlinedButton(onClick = vm::testConnection, enabled = !ui.busy, modifier = Modifier.heightIn(min = 48.dp)) {
                Text("Prova connessione")
            }
        }
        Button(onClick = vm::syncNow, enabled = !ui.busy, modifier = Modifier.fillMaxWidth().heightIn(min = 48.dp)) {
            Text(if (ui.busy) "Un momento..." else "Sincronizza ora")
        }
        ui.message?.let { Text(it, style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.primary) }
        if (sync.lastStatus == SyncKeys.STATUS_UNAUTHORIZED) {
            Text("Token non valido o revocato", style = MaterialTheme.typography.bodyMedium, color = MaterialTheme.colorScheme.error)
        }
        SyncStatusLine(sync)
        Text(
            "La sincronizzazione parte da sola quando sei in Wi-Fi e il PC è acceso. Se il PC è spento non succede nulla di male: le modifiche restano sul telefono.",
            style = MaterialTheme.typography.bodySmall,
            color = MaterialTheme.colorScheme.onSurfaceVariant,
        )
    }
}
