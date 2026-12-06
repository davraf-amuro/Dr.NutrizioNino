package it.davraf.nutrizionino.ui.recipes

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
import androidx.compose.material.icons.filled.Add
import androidx.compose.material.icons.filled.Close
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.Button
import androidx.compose.material3.ExtendedFloatingActionButton
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.ListItem
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.NutrizioNinoApp
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.SaveRecipeResult
import it.davraf.nutrizionino.data.RecipeDetail
import it.davraf.nutrizionino.data.db.NutrientLine
import it.davraf.nutrizionino.data.db.RecipeEntity
import it.davraf.nutrizionino.data.db.isRejectedLocal
import it.davraf.nutrizionino.data.db.isUnsyncedLocal
import it.davraf.nutrizionino.domain.GramsRules
import it.davraf.nutrizionino.domain.RecipeRules
import it.davraf.nutrizionino.ui.components.EmptyHint
import it.davraf.nutrizionino.ui.components.FoodPicker
import it.davraf.nutrizionino.ui.components.GramsField
import it.davraf.nutrizionino.ui.components.LabeledRow
import it.davraf.nutrizionino.ui.components.containerViewModel
import it.davraf.nutrizionino.ui.components.formatNumber
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.stateIn
import kotlinx.coroutines.launch
import java.util.UUID

// ------------------------------------------------------------------ elenco

class RecipesViewModel(repo: AppRepository) : ViewModel() {
    val recipes: StateFlow<List<RecipeEntity>> = repo.observeRecipes()
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())
}

@Composable
fun RecipesScreen(onOpen: (String) -> Unit, onNew: () -> Unit, contentPadding: PaddingValues) {
    val vm = containerViewModel { RecipesViewModel(it.repository) }
    val recipes by vm.recipes.collectAsStateWithLifecycle()
    Box(Modifier.fillMaxSize().padding(contentPadding)) {
        if (recipes.isEmpty()) {
            EmptyHint("Ancora nessuna ricetta. Si scaricano dal PC con la sincronizzazione, oppure creane una tua dagli alimenti.")
        } else {
            LazyColumn(contentPadding = PaddingValues(bottom = 88.dp)) {
                items(recipes, key = { it.id }) { r ->
                    ListItem(
                        headlineContent = { Text(r.name) },
                        supportingContent = {
                            val parts = buildList {
                                add("${formatNumber(r.weightGrams, 0)} g")
                                if (r.pending) add("da inviare")
                                else if (r.isRejectedLocal()) add("rifiutata dal PC")
                                else if (r.isLocal) add("creata sul telefono")
                            }
                            Text(parts.joinToString(" · "))
                        },
                        modifier = Modifier.heightIn(min = 56.dp).clickable { onOpen(r.id) },
                    )
                }
            }
        }
        ExtendedFloatingActionButton(
            onClick = onNew,
            icon = { Icon(Icons.Default.Add, contentDescription = null) },
            text = { Text("Nuova ricetta") },
            modifier = Modifier.align(Alignment.BottomEnd).padding(16.dp),
        )
    }
}

// ------------------------------------------------------------------ dettaglio

class RecipeDetailViewModel(private val repo: AppRepository, private val id: String) : ViewModel() {
    val detail: StateFlow<RecipeDetail?> = repo.observeRecipeDetail(id)
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)

    /** Messaggio quando la ricetta non si può più eliminare (nel frattempo il PC l'ha ricevuta). */
    val deleteRefused = MutableStateFlow(false)

    fun deleteUnsynced(onDone: () -> Unit) {
        viewModelScope.launch {
            if (repo.deleteUnsyncedRecipe(id)) onDone() else deleteRefused.value = true
        }
    }
}

@Composable
fun RecipeDetailScreen(
    id: String,
    onCopy: (String) -> Unit,
    onEdit: (String) -> Unit,
    onDeleted: () -> Unit,
    contentPadding: PaddingValues,
) {
    val vm = containerViewModel(key = "recipe-$id") { RecipeDetailViewModel(it.repository, id) }
    val detail by vm.detail.collectAsStateWithLifecycle()
    val deleteRefused by vm.deleteRefused.collectAsStateWithLifecycle()
    var confirmDelete by remember { mutableStateOf(false) }
    val d = detail
    if (d == null) {
        EmptyHint("Ricetta non disponibile sul telefono.", Modifier.padding(contentPadding))
        return
    }
    LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(
        top = contentPadding.calculateTopPadding(), bottom = contentPadding.calculateBottomPadding() + 16.dp,
    )) {
        item {
            Column(Modifier.padding(16.dp), verticalArrangement = Arrangement.spacedBy(4.dp)) {
                Text(d.recipe.name, style = MaterialTheme.typography.headlineSmall)
                Text("Peso: ${formatNumber(d.recipe.weightGrams, 0)} g", style = MaterialTheme.typography.bodyMedium)
                if (d.recipe.pending) Text("Da inviare al PC", style = MaterialTheme.typography.bodyMedium)
                d.recipe.lastError?.let {
                    Text("Il PC non l'ha accettata: $it", color = MaterialTheme.colorScheme.error, style = MaterialTheme.typography.bodySmall)
                }
                if (d.recipe.isRejectedLocal()) {
                    Button(onClick = { onEdit(d.recipe.id) }, modifier = Modifier.heightIn(min = 48.dp)) {
                        Text("Correggi e reinvia")
                    }
                }
                if (d.recipe.isUnsyncedLocal()) {
                    OutlinedButton(onClick = { confirmDelete = true }, modifier = Modifier.heightIn(min = 48.dp)) {
                        Text("Elimina dal telefono")
                    }
                }
                if (deleteRefused) {
                    Text(
                        "Non eliminata: nel frattempo il PC l'ha ricevuta.",
                        color = MaterialTheme.colorScheme.error,
                        style = MaterialTheme.typography.bodySmall,
                    )
                }
                OutlinedButton(onClick = { onCopy(d.recipe.id) }, modifier = Modifier.heightIn(min = 48.dp)) {
                    Text("Modifica (crea una copia)")
                }
                Text(
                    "La ricetta originale resta com'è: la modifica crea sempre una nuova ricetta.",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
            }
        }
        item { SectionTitle("Ingredienti") }
        items(d.ingredients.size) { i ->
            val ing = d.ingredients[i]
            LabeledRow(ing.foodName, "${formatNumber(ing.grams)} g")
        }
        item { SectionTitle(if (d.isLocalPreview) "Nutrienti (anteprima sul telefono, sul totale)" else "Nutrienti sul totale") }
        nutrientItems("tot", d.totals)
        item { SectionTitle("Nutrienti per 100 g") }
        nutrientItems("p100", d.per100)
    }
    if (confirmDelete) {
        AlertDialog(
            onDismissRequest = { confirmDelete = false },
            title = { Text("Eliminare questa ricetta?") },
            text = { Text("Verrà tolta solo dal telefono: il PC non l'ha ancora ricevuta.") },
            confirmButton = {
                TextButton(onClick = {
                    confirmDelete = false
                    vm.deleteUnsynced(onDeleted)
                }) { Text("Elimina") }
            },
            dismissButton = { TextButton(onClick = { confirmDelete = false }) { Text("Annulla") } },
        )
    }
}

private fun androidx.compose.foundation.lazy.LazyListScope.nutrientItems(prefix: String, lines: List<NutrientLine>) {
    if (lines.isEmpty()) {
        item(key = "$prefix-empty") { EmptyHint("Nessun valore disponibile.") }
    }
    items(lines, key = { "$prefix-${it.nutrientId}" }) { line ->
        LabeledRow(line.name, "${formatNumber(line.quantity, 1)} ${line.unitAbbreviation.orEmpty()}".trim())
    }
}

@Composable
private fun SectionTitle(text: String) {
    Text(text, style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary, modifier = Modifier.padding(16.dp, 12.dp, 16.dp, 4.dp))
}

// ------------------------------------------------------------------ editor

class EditorIngredient(val key: String, val foodId: String, val foodName: String, val gramsText: String)

data class RecipeForm(
    val loaded: Boolean = false,
    val name: String = "",
    val ingredients: List<EditorIngredient> = emptyList(),
    val picking: Boolean = false,
    val preview: List<NutrientLine> = emptyList(),
    val previewWeight: Double = 0.0,
    /** Errore mostrato sotto il nome (nome già usato) o sull'elenco ingredienti (limiti). */
    val nameError: String? = null,
    val limitError: String? = null,
)

/**
 * [copyFromId]: parte da una ricetta esistente e salva una ricetta nuova.
 * [editId]: corregge una ricetta locale rifiutata dal PC (stesso id) e la reinvia.
 */
class RecipeEditorViewModel(
    private val repo: AppRepository,
    private val copyFromId: String?,
    private val editId: String?,
) : ViewModel() {
    private val _form = MutableStateFlow(RecipeForm(loaded = copyFromId == null && editId == null))
    val form: StateFlow<RecipeForm> = _form

    init {
        val sourceId = editId ?: copyFromId
        if (sourceId != null) {
            viewModelScope.launch {
                val source = repo.getRecipe(sourceId)
                val lines = repo.recipeIngredientsOf(sourceId)
                // Copia: nome univoco "<nome> (copia)", "(copia 2)"...; il telefono salva sempre una ricetta NUOVA.
                val name = if (editId != null) source?.name.orEmpty()
                else RecipeRules.suggestCopyName(source?.name.orEmpty(), repo.recipeNames())
                _form.value = RecipeForm(
                    loaded = true,
                    name = name,
                    ingredients = lines.map { EditorIngredient(UUID.randomUUID().toString(), it.foodId, it.foodName, gramsToText(it.grams)) },
                )
                refreshPreview()
            }
        }
    }

    val isEditing: Boolean get() = editId != null

    private fun gramsToText(grams: Double) = RecipeRules.addGramsText("", grams.toString())

    fun setName(v: String) { _form.value = _form.value.copy(name = v.take(Config.RECIPE_NAME_MAX_LENGTH), nameError = null) }
    fun startPicking() { _form.value = _form.value.copy(picking = true) }
    fun stopPicking() { _form.value = _form.value.copy(picking = false) }

    /** Un alimento già presente non crea una seconda riga: la quantità si somma a quella esistente. */
    fun addFood(foodId: String, name: String) {
        val f = _form.value
        val existing = f.ingredients.any { it.foodId == foodId }
        val list = if (existing) f.ingredients else f.ingredients + EditorIngredient(UUID.randomUUID().toString(), foodId, name, "")
        _form.value = f.copy(ingredients = list, picking = false)
        refreshPreview()
    }

    fun setGrams(key: String, text: String) {
        val f = _form.value
        _form.value = f.copy(ingredients = f.ingredients.map { if (it.key == key) EditorIngredient(it.key, it.foodId, it.foodName, text) else it })
        refreshPreview()
    }

    fun remove(key: String) {
        val f = _form.value
        _form.value = f.copy(ingredients = f.ingredients.filterNot { it.key == key })
        refreshPreview()
    }

    private fun validIngredients(f: RecipeForm): List<Pair<String, Double>> =
        f.ingredients.mapNotNull { ing -> GramsRules.parse(ing.gramsText)?.let { ing.foodId to it } }

    private fun limitError(f: RecipeForm): String? =
        RecipeRules.limitError(f.ingredients.size, validIngredients(f).sumOf { it.second })

    private fun refreshPreview() {
        viewModelScope.launch {
            val nutrition = repo.computeNutrition(validIngredients(_form.value))
            val lines = repo.toLines(nutrition.nutrients)
            _form.value = _form.value.copy(preview = lines, previewWeight = nutrition.weightGrams, limitError = limitError(_form.value))
        }
    }

    fun canSave(f: RecipeForm = _form.value): Boolean =
        f.name.isNotBlank() && f.ingredients.isNotEmpty() &&
            f.ingredients.all { GramsRules.parse(it.gramsText) != null } && limitError(f) == null

    fun save(onSaved: (String) -> Unit) {
        val f = _form.value
        if (!canSave(f)) return
        viewModelScope.launch {
            when (val result = repo.saveRecipe(editId, f.name, validIngredients(f))) {
                is SaveRecipeResult.Saved -> onSaved(result.id)
                SaveRecipeResult.NameTaken -> _form.value = _form.value.copy(nameError = RecipeRules.MSG_NAME_TAKEN)
                is SaveRecipeResult.OutOfLimits -> _form.value = _form.value.copy(limitError = result.message)
                SaveRecipeResult.NotEditable -> _form.value = _form.value.copy(nameError = RecipeRules.MSG_NOT_EDITABLE)
            }
        }
    }
}

@Composable
fun RecipeEditorScreen(copyFromId: String?, editId: String?, onSaved: (String) -> Unit, onClose: () -> Unit, contentPadding: PaddingValues) {
    val repo = (LocalContext.current.applicationContext as NutrizioNinoApp).container.repository
    val vm = containerViewModel(key = "recipe-editor-$copyFromId-$editId") { RecipeEditorViewModel(it.repository, copyFromId, editId) }
    val form by vm.form.collectAsStateWithLifecycle()
    if (!form.loaded) return

    if (form.picking) {
        Column(Modifier.fillMaxSize().padding(contentPadding)) {
            Row(Modifier.fillMaxWidth().padding(start = 16.dp), verticalAlignment = Alignment.CenterVertically) {
                Text("Scegli un ingrediente", style = MaterialTheme.typography.titleMedium, modifier = Modifier.weight(1f))
                IconButton(onClick = vm::stopPicking, modifier = Modifier.heightIn(min = 48.dp)) {
                    Icon(Icons.Default.Close, contentDescription = "Chiudi la ricerca")
                }
            }
            FoodPicker(repo = repo, onPick = { vm.addFood(it.food.id, it.food.name) }, modifier = Modifier.weight(1f))
        }
        return
    }

    Column(Modifier.fillMaxSize().padding(contentPadding)) {
        LazyColumn(Modifier.weight(1f), contentPadding = PaddingValues(16.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            item {
                OutlinedTextField(
                    value = form.name,
                    onValueChange = vm::setName,
                    label = { Text("Nome della ricetta") },
                    isError = form.nameError != null,
                    supportingText = form.nameError?.let { msg -> { Text(msg) } },
                    singleLine = true,
                    modifier = Modifier.fillMaxWidth(),
                )
            }
            item { Text("Ingredienti", style = MaterialTheme.typography.titleSmall, color = MaterialTheme.colorScheme.primary) }
            form.limitError?.let { msg ->
                item { Text(msg, color = MaterialTheme.colorScheme.error, style = MaterialTheme.typography.bodySmall) }
            }
            items(form.ingredients, key = { it.key }) { ing ->
                Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
                    Text(ing.foodName, modifier = Modifier.weight(1f).padding(end = 8.dp))
                    GramsField(ing.gramsText, { vm.setGrams(ing.key, it) }, Modifier.weight(0.6f), label = "g")
                    IconButton(onClick = { vm.remove(ing.key) }, modifier = Modifier.heightIn(min = 48.dp)) {
                        Icon(Icons.Default.Close, contentDescription = "Togli ${ing.foodName}")
                    }
                }
            }
            item {
                OutlinedButton(onClick = vm::startPicking, modifier = Modifier.heightIn(min = 48.dp)) { Text("Aggiungi ingrediente") }
            }
            item {
                Text(
                    "Anteprima nutrienti (peso ${formatNumber(form.previewWeight, 0)} g)",
                    style = MaterialTheme.typography.titleSmall,
                    color = MaterialTheme.colorScheme.primary,
                )
                Text(
                    "Calcolata sul telefono: il PC la ricalcola quando riceve la ricetta.",
                    style = MaterialTheme.typography.bodySmall,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                )
            }
            items(form.preview, key = { "pv-${it.nutrientId}" }) { line ->
                LabeledRow(line.name, "${formatNumber(line.quantity, 1)} ${line.unitAbbreviation.orEmpty()}".trim())
            }
        }
        Row(Modifier.fillMaxWidth().padding(16.dp), horizontalArrangement = Arrangement.spacedBy(12.dp)) {
            TextButton(onClick = onClose, modifier = Modifier.heightIn(min = 48.dp)) { Text("Annulla") }
            Button(
                onClick = { vm.save(onSaved) },
                enabled = vm.canSave(form),
                modifier = Modifier.weight(1f).heightIn(min = 48.dp),
            ) { Text(if (vm.isEditing) "Salva e reinvia" else "Salva come nuova ricetta") }
        }
    }
}
