package it.davraf.nutrizionino.ui.diary

import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.DropdownMenu
import androidx.compose.material3.DropdownMenuItem
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TimePicker
import androidx.compose.material3.rememberTimePickerState
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.NutrizioNinoApp
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.db.FoodEntity
import it.davraf.nutrizionino.domain.GramsRules
import it.davraf.nutrizionino.domain.SectionPicker
import it.davraf.nutrizionino.domain.SectionRef
import it.davraf.nutrizionino.ui.components.FoodPicker
import it.davraf.nutrizionino.ui.components.GramsField
import it.davraf.nutrizionino.ui.components.containerViewModel
import it.davraf.nutrizionino.ui.components.formatNumber
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import java.time.Instant
import java.time.LocalDate
import java.time.LocalTime
import java.time.ZoneId

data class EntryForm(
    val loaded: Boolean = false,
    val food: FoodEntity? = null,
    val provisional: Boolean = false,
    val provisionalName: String = "",
    val gramsText: String = "",
    val sectionId: String? = null,
    val time: LocalTime = LocalTime.now().withSecond(0).withNano(0),
)

class EntryEditorViewModel(
    private val repo: AppRepository,
    private val day: LocalDate,
    val entryId: String?,
) : ViewModel() {
    private val _form = MutableStateFlow(EntryForm(loaded = entryId == null))
    val form: StateFlow<EntryForm> = _form
    private var sectionTouched = false

    val sections: StateFlow<List<SectionRef>> = repo.observeSections()
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())

    init {
        viewModelScope.launch {
            val existing = entryId?.let { repo.getEntry(it) }
            if (existing != null) {
                sectionTouched = true
                _form.value = EntryForm(
                    loaded = true,
                    food = existing.foodId?.let { repo.getFood(it) },
                    provisional = existing.foodId == null,
                    provisionalName = if (existing.foodId == null) existing.foodName else "",
                    gramsText = formatNumber(existing.grams, 2).replace(".", ""),
                    sectionId = existing.sectionId,
                    time = Instant.ofEpochMilli(existing.eatenAtMillis).atZone(ZoneId.systemDefault()).toLocalTime().withSecond(0).withNano(0),
                )
            } else {
                _form.value = _form.value.copy(loaded = true)
                // Preselezione della sezione dall'ora, appena i lookup sono disponibili.
                val list = repo.observeSections().first { it.isNotEmpty() }
                if (!sectionTouched) _form.value = _form.value.copy(sectionId = SectionPicker.pick(list, _form.value.time)?.id)
            }
        }
    }

    fun pickFood(food: FoodEntity) { _form.value = _form.value.copy(food = food, provisional = false) }
    fun startProvisional() { _form.value = _form.value.copy(food = null, provisional = true) }
    fun changeFood() { _form.value = _form.value.copy(food = null, provisional = false) }
    fun setName(text: String) { _form.value = _form.value.copy(provisionalName = text.take(Config.DIARY_FOOD_NAME_MAX_LENGTH)) }
    fun setGrams(text: String) { _form.value = _form.value.copy(gramsText = text) }
    fun setSection(id: String) {
        sectionTouched = true
        _form.value = _form.value.copy(sectionId = id)
    }

    fun setTime(time: LocalTime) {
        val current = _form.value
        val auto = if (sectionTouched) current.sectionId else SectionPicker.pick(sections.value, time)?.id ?: current.sectionId
        _form.value = current.copy(time = time, sectionId = auto)
    }

    fun canSave(f: EntryForm = _form.value): Boolean =
        GramsRules.parseDiary(f.gramsText) != null && (f.food != null || (f.provisional && f.provisionalName.isNotBlank()))

    fun save(onDone: () -> Unit) {
        val f = _form.value
        val grams = GramsRules.parseDiary(f.gramsText) ?: return
        if (!canSave(f)) return
        viewModelScope.launch {
            repo.saveEntry(entryId, day, f.time, f.sectionId, f.food, f.provisionalName, grams)
            onDone()
        }
    }

    fun delete(onDone: () -> Unit) {
        val id = entryId ?: return
        viewModelScope.launch {
            repo.deleteEntry(id)
            onDone()
        }
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun EntryEditorScreen(day: LocalDate, entryId: String?, onClose: () -> Unit, contentPadding: PaddingValues) {
    val repo = (LocalContext.current.applicationContext as NutrizioNinoApp).container.repository
    val vm = containerViewModel(key = "entry-$entryId-$day") {
        EntryEditorViewModel(it.repository, day, entryId)
    }
    val form by vm.form.collectAsStateWithLifecycle()
    val sections by vm.sections.collectAsStateWithLifecycle()
    var timeDialog by remember { mutableStateOf(false) }
    var confirmDelete by remember { mutableStateOf(false) }
    var sectionMenu by remember { mutableStateOf(false) }

    if (!form.loaded) return

    Column(Modifier.fillMaxSize().padding(contentPadding)) {
        if (form.food == null && !form.provisional) {
            Text("Cosa hai mangiato?", style = MaterialTheme.typography.titleMedium, modifier = Modifier.padding(16.dp, 8.dp))
            FoodPicker(
                repo = repo,
                onPick = { vm.pickFood(it.food) },
                modifier = Modifier.weight(1f),
                footer = {
                    TextButton(onClick = vm::startProvisional, modifier = Modifier.padding(8.dp).heightIn(min = 48.dp)) {
                        Text("Non lo trovo: registra a testo libero")
                    }
                },
            )
        } else {
            Column(
                Modifier.weight(1f).verticalScroll(rememberScrollState()).padding(16.dp),
                verticalArrangement = Arrangement.spacedBy(12.dp),
            ) {
                if (form.provisional) {
                    OutlinedTextField(
                        value = form.provisionalName,
                        onValueChange = vm::setName,
                        label = { Text("Cosa hai mangiato") },
                        supportingText = { Text("Voce provvisoria: potrai collegarla a un alimento dal PC.") },
                        singleLine = true,
                        modifier = Modifier.fillMaxWidth(),
                    )
                } else {
                    Text(form.food?.name.orEmpty(), style = MaterialTheme.typography.titleLarge)
                }
                TextButton(onClick = vm::changeFood, modifier = Modifier.heightIn(min = 48.dp)) { Text("Cambia alimento") }
                GramsField(form.gramsText, vm::setGrams, Modifier.fillMaxWidth(), error = GramsRules.diaryError(form.gramsText))

                Column {
                    Text("Pasto", style = MaterialTheme.typography.labelLarge)
                    OutlinedButton(onClick = { sectionMenu = true }, modifier = Modifier.heightIn(min = 48.dp).fillMaxWidth()) {
                        Text(sections.firstOrNull { it.id == form.sectionId }?.name ?: "Scegli il pasto")
                    }
                    DropdownMenu(expanded = sectionMenu, onDismissRequest = { sectionMenu = false }) {
                        sections.forEach { s ->
                            DropdownMenuItem(text = { Text(s.name) }, onClick = {
                                vm.setSection(s.id)
                                sectionMenu = false
                            })
                        }
                    }
                }
                Column {
                    Text("Orario", style = MaterialTheme.typography.labelLarge)
                    OutlinedButton(onClick = { timeDialog = true }, modifier = Modifier.heightIn(min = 48.dp).fillMaxWidth()) {
                        Text(form.time.toString())
                    }
                }
            }
            Row(Modifier.fillMaxWidth().padding(16.dp), horizontalArrangement = Arrangement.spacedBy(12.dp)) {
                if (vm.entryId != null) {
                    OutlinedButton(onClick = { confirmDelete = true }, modifier = Modifier.heightIn(min = 48.dp)) { Text("Elimina") }
                }
                OutlinedButton(onClick = onClose, modifier = Modifier.heightIn(min = 48.dp)) { Text("Annulla") }
                Button(
                    onClick = { vm.save(onClose) },
                    enabled = vm.canSave(form),
                    modifier = Modifier.weight(1f).heightIn(min = 48.dp),
                ) { Text("Salva") }
            }
        }
    }

    if (timeDialog) {
        val state = rememberTimePickerState(initialHour = form.time.hour, initialMinute = form.time.minute, is24Hour = true)
        AlertDialog(
            onDismissRequest = { timeDialog = false },
            confirmButton = {
                TextButton(onClick = {
                    vm.setTime(LocalTime.of(state.hour, state.minute))
                    timeDialog = false
                }) { Text("Ok") }
            },
            dismissButton = { TextButton(onClick = { timeDialog = false }) { Text("Annulla") } },
            text = { TimePicker(state = state) },
        )
    }
    if (confirmDelete) {
        AlertDialog(
            onDismissRequest = { confirmDelete = false },
            title = { Text("Eliminare questa voce?") },
            text = { Text("Verrà tolta dal diario anche sul PC alla prossima sincronizzazione.") },
            confirmButton = { TextButton(onClick = { confirmDelete = false; vm.delete(onClose) }) { Text("Elimina") } },
            dismissButton = { TextButton(onClick = { confirmDelete = false }) { Text("Annulla") } },
        )
    }
}
