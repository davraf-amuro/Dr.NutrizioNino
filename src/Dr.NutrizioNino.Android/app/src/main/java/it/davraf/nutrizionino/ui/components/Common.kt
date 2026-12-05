package it.davraf.nutrizionino.ui.components

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.clickable
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.Icon
import androidx.compose.material3.ListItem
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.collectAsState
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.ViewModelProvider
import androidx.lifecycle.viewmodel.compose.viewModel
import androidx.compose.ui.platform.LocalContext
import it.davraf.nutrizionino.AppContainer
import it.davraf.nutrizionino.NutrizioNinoApp
import it.davraf.nutrizionino.SyncKeys
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.SyncStatusInfo
import it.davraf.nutrizionino.data.db.FoodListItem
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.flatMapLatest
import kotlinx.coroutines.flow.MutableStateFlow
import java.text.NumberFormat
import java.time.Instant
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

val ItalianLocale: Locale = Locale.ITALY

/** ViewModel creato con accesso al container delle dipendenze. */
@Composable
inline fun <reified VM : ViewModel> containerViewModel(key: String? = null, crossinline build: (AppContainer) -> VM): VM {
    val container = (LocalContext.current.applicationContext as NutrizioNinoApp).container
    return viewModel(
        key = key,
        factory = object : ViewModelProvider.Factory {
            @Suppress("UNCHECKED_CAST")
            override fun <T : ViewModel> create(modelClass: Class<T>): T = build(container) as T
        },
    )
}

fun formatNumber(value: Double, maxDecimals: Int = 1): String {
    val nf = NumberFormat.getNumberInstance(ItalianLocale)
    nf.maximumFractionDigits = maxDecimals
    nf.minimumFractionDigits = 0
    return nf.format(value)
}

fun formatKcal(value: Double): String = "${formatNumber(value, 0)} kcal"

private val dateTimeFormat = DateTimeFormatter.ofPattern("d MMM yyyy 'alle' HH:mm", ItalianLocale)
private val dateFormat = DateTimeFormatter.ofPattern("d MMM yyyy", ItalianLocale)

fun formatDateTime(millis: Long): String =
    dateTimeFormat.format(Instant.ofEpochMilli(millis).atZone(ZoneId.systemDefault()))

fun formatDate(millis: Long): String = dateFormat.format(Instant.ofEpochMilli(millis).atZone(ZoneId.systemDefault()))

/** Indicatore discreto: nessun errore invasivo se il PC è spento. Stato espresso a parole. */
fun syncSummary(info: SyncStatusInfo): String {
    val parts = mutableListOf<String>()
    if (info.pendingCount > 0) parts += "${info.pendingCount} da inviare"
    parts += when {
        info.lastStatus == SyncKeys.STATUS_UNAUTHORIZED -> "token non valido: controlla le impostazioni"
        info.lastSuccessMillis != null -> "ultima sincronizzazione: ${formatDateTime(info.lastSuccessMillis)}"
        else -> "non ancora sincronizzato"
    }
    return parts.joinToString(" · ").replaceFirstChar { it.uppercase() }
}

@Composable
fun SyncStatusLine(info: SyncStatusInfo, modifier: Modifier = Modifier) {
    Text(
        text = syncSummary(info),
        style = MaterialTheme.typography.bodySmall,
        color = MaterialTheme.colorScheme.onSurfaceVariant,
        modifier = modifier,
    )
}

@Composable
fun EmptyHint(text: String, modifier: Modifier = Modifier) {
    Text(
        text = text,
        style = MaterialTheme.typography.bodyMedium,
        color = MaterialTheme.colorScheme.onSurfaceVariant,
        modifier = modifier.padding(16.dp),
    )
}

@Composable
fun GramsField(
    value: String,
    onChange: (String) -> Unit,
    modifier: Modifier = Modifier,
    label: String = "Quantità (g)",
    error: String? = null,
) {
    OutlinedTextField(
        value = value,
        onValueChange = onChange,
        label = { Text(label) },
        singleLine = true,
        isError = error != null,
        supportingText = error?.let { msg -> { Text(msg) } },
        keyboardOptions = KeyboardOptions(keyboardType = KeyboardType.Decimal),
        modifier = modifier,
    )
}

/**
 * Ricerca di un alimento: con la casella vuota compaiono in testa i recenti del diario,
 * poi (o con un testo) i risultati per nome o marca.
 */
@OptIn(ExperimentalCoroutinesApi::class)
@Composable
fun FoodPicker(
    repo: AppRepository,
    onPick: (FoodListItem) -> Unit,
    modifier: Modifier = Modifier,
    footer: @Composable (() -> Unit)? = null,
) {
    var query by remember { mutableStateOf("") }
    val queryFlow = remember { MutableStateFlow("") }
    val results by remember(repo) {
        queryFlow.flatMapLatest { q -> if (q.isBlank()) repo.recentFoods() else repo.searchFoods(q) }
    }.collectAsState(initial = emptyList())

    Column(modifier) {
        OutlinedTextField(
            value = query,
            onValueChange = {
                query = it
                queryFlow.value = it
            },
            label = { Text("Cerca per nome o marca") },
            leadingIcon = { Icon(Icons.Default.Search, contentDescription = null) },
            singleLine = true,
            modifier = Modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 8.dp),
        )
        if (query.isBlank() && results.isNotEmpty()) {
            Text(
                "Usati di recente",
                style = MaterialTheme.typography.labelLarge,
                modifier = Modifier.padding(horizontal = 16.dp),
            )
        }
        LazyColumn(Modifier.weight(1f, fill = true)) {
            if (results.isEmpty()) {
                item {
                    EmptyHint(
                        if (query.isBlank()) "Scrivi il nome di un alimento per cercarlo."
                        else "Nessun alimento trovato. Se non c'è, puoi registrarlo a testo libero.",
                    )
                }
            }
            items(results, key = { it.food.id }) { item -> FoodRow(item, onClick = { onPick(item) }) }
            if (footer != null) item { footer() }
        }
    }
}

@Composable
fun FoodRow(item: FoodListItem, onClick: () -> Unit, modifier: Modifier = Modifier) {
    ListItem(
        headlineContent = { Text(item.food.name) },
        supportingContent = item.brandName?.let { brand -> { Text(brand) } },
        modifier = modifier.heightIn(min = 56.dp).clickable(onClick = onClick),
    )
}

@Composable
fun LabeledRow(label: String, value: String, modifier: Modifier = Modifier) {
    Row(
        modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 8.dp),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Text(label, style = MaterialTheme.typography.bodyLarge)
        Text(value, style = MaterialTheme.typography.bodyLarge, color = MaterialTheme.colorScheme.onSurfaceVariant)
    }
}

@Composable
fun LinkButton(text: String, onClick: () -> Unit, modifier: Modifier = Modifier) {
    TextButton(onClick = onClick, modifier = modifier.heightIn(min = 48.dp)) { Text(text) }
}
