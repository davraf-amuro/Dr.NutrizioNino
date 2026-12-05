package it.davraf.nutrizionino.ui.diary

import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowLeft
import androidx.compose.material.icons.automirrored.filled.KeyboardArrowRight
import androidx.compose.material.icons.filled.Add
import androidx.compose.material3.ExtendedFloatingActionButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.ListItem
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.DiaryDay
import it.davraf.nutrizionino.data.SyncStatusInfo
import it.davraf.nutrizionino.domain.DiaryItem
import it.davraf.nutrizionino.ui.components.EmptyHint
import it.davraf.nutrizionino.ui.components.ItalianLocale
import it.davraf.nutrizionino.ui.components.SyncStatusLine
import it.davraf.nutrizionino.ui.components.containerViewModel
import it.davraf.nutrizionino.ui.components.formatKcal
import it.davraf.nutrizionino.ui.components.formatNumber
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.flatMapLatest
import kotlinx.coroutines.flow.stateIn
import java.time.Instant
import java.time.LocalDate
import java.time.ZoneId
import java.time.format.DateTimeFormatter

@OptIn(ExperimentalCoroutinesApi::class)
class DiaryViewModel(repo: AppRepository) : ViewModel() {
    val day = MutableStateFlow(LocalDate.now())

    val state: StateFlow<DiaryDay?> = day.flatMapLatest { repo.observeDay(it) }
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)

    val syncStatus: StateFlow<SyncStatusInfo> = repo.observeSyncStatus()
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), SyncStatusInfo(0, null, null))

    fun shift(days: Long) { day.value = day.value.plusDays(days) }
    fun today() { day.value = LocalDate.now() }
}

private val dayFormat = DateTimeFormatter.ofPattern("EEEE d MMMM", ItalianLocale)
private val timeFormat = DateTimeFormatter.ofPattern("HH:mm", ItalianLocale)

fun dayLabel(day: LocalDate, today: LocalDate = LocalDate.now()): String = when (day) {
    today -> "Oggi"
    today.minusDays(1) -> "Ieri"
    today.plusDays(1) -> "Domani"
    else -> dayFormat.format(day).replaceFirstChar { it.uppercase() }
}

@Composable
fun DiaryScreen(onAdd: (LocalDate) -> Unit, onEdit: (id: String, day: LocalDate) -> Unit, contentPadding: PaddingValues) {
    val vm = containerViewModel { DiaryViewModel(it.repository) }
    val day by vm.day.collectAsStateWithLifecycle()
    val state by vm.state.collectAsStateWithLifecycle()
    val sync by vm.syncStatus.collectAsStateWithLifecycle()

    Box(Modifier.fillMaxSize().padding(contentPadding)) {
        Column(Modifier.fillMaxSize()) {
            Row(Modifier.fillMaxWidth().padding(horizontal = 4.dp), verticalAlignment = Alignment.CenterVertically) {
                IconButton(onClick = { vm.shift(-1) }, modifier = Modifier.heightIn(min = 48.dp)) {
                    Icon(Icons.AutoMirrored.Filled.KeyboardArrowLeft, contentDescription = "Giorno precedente")
                }
                TextButton(onClick = { vm.today() }, modifier = Modifier.weight(1f).heightIn(min = 48.dp)) {
                    Text(dayLabel(day), style = MaterialTheme.typography.titleMedium)
                }
                IconButton(onClick = { vm.shift(1) }, modifier = Modifier.heightIn(min = 48.dp)) {
                    Icon(Icons.AutoMirrored.Filled.KeyboardArrowRight, contentDescription = "Giorno successivo")
                }
            }
            val current = state
            Text(
                text = if (current == null || current.entryCount == 0) "Nessuna voce"
                else "Totale del giorno: ${formatKcal(current.totalKcal)}",
                style = MaterialTheme.typography.titleSmall,
                modifier = Modifier.padding(horizontal = 16.dp),
            )
            SyncStatusLine(sync, Modifier.padding(horizontal = 16.dp, vertical = 2.dp))
            if (current == null || current.entryCount == 0) {
                EmptyHint("Giornata ancora vuota. Quando vuoi, aggiungi quello che hai mangiato: va bene anche più tardi.")
            } else {
                LazyColumn(contentPadding = PaddingValues(bottom = 88.dp)) {
                    current.groups.forEach { group ->
                        item(key = "h-${group.sectionId}") {
                            Row(
                                Modifier.fillMaxWidth().padding(horizontal = 16.dp, vertical = 8.dp),
                                horizontalArrangement = Arrangement.SpaceBetween,
                            ) {
                                Text(group.sectionName, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary)
                                Text(formatKcal(group.kcal), style = MaterialTheme.typography.labelLarge)
                            }
                        }
                        items(group.items, key = { it.id }) { item ->
                            EntryRow(item, onClick = { onEdit(item.id, day) })
                        }
                    }
                }
            }
        }
        ExtendedFloatingActionButton(
            onClick = { onAdd(day) },
            icon = { Icon(Icons.Default.Add, contentDescription = null) },
            text = { Text("Aggiungi") },
            modifier = Modifier.align(Alignment.BottomEnd).padding(16.dp),
        )
    }
}

@Composable
private fun EntryRow(item: DiaryItem, onClick: () -> Unit) {
    val time = timeFormat.format(Instant.ofEpochMilli(item.eatenAtMillis).atZone(ZoneId.systemDefault()))
    ListItem(
        headlineContent = { Text(item.foodName) },
        supportingContent = {
            Column {
                val parts = buildList {
                    add("$time · ${formatNumber(item.grams)} g")
                    if (item.isProvisional) add("voce provvisoria")
                    if (item.pending) add("da inviare")
                }
                Text(parts.joinToString(" · "))
                item.lastError?.let {
                    Text("Il PC non l'ha accettata: $it", style = MaterialTheme.typography.bodySmall, color = MaterialTheme.colorScheme.error)
                }
            }
        },
        trailingContent = { item.kcal?.let { Text(formatKcal(it)) } },
        modifier = Modifier.heightIn(min = 56.dp).clickable(onClick = onClick),
    )
}
