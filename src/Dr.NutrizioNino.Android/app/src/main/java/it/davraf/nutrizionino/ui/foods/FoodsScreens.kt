package it.davraf.nutrizionino.ui.foods

import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.filled.Search
import androidx.compose.material3.Icon
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import androidx.lifecycle.ViewModel
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import androidx.lifecycle.viewModelScope
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.db.FoodListItem
import it.davraf.nutrizionino.data.db.NutrientLine
import it.davraf.nutrizionino.ui.components.EmptyHint
import it.davraf.nutrizionino.ui.components.FoodRow
import it.davraf.nutrizionino.ui.components.LabeledRow
import it.davraf.nutrizionino.ui.components.containerViewModel
import it.davraf.nutrizionino.ui.components.formatDate
import it.davraf.nutrizionino.ui.components.formatNumber
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.SharingStarted
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.flatMapLatest
import kotlinx.coroutines.flow.stateIn

@OptIn(ExperimentalCoroutinesApi::class)
class FoodsViewModel(repo: AppRepository) : ViewModel() {
    val query = MutableStateFlow("")
    val results: StateFlow<List<FoodListItem>> = query.flatMapLatest { repo.searchFoods(it) }
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())
}

@Composable
fun FoodsScreen(onOpen: (String) -> Unit, contentPadding: PaddingValues) {
    val vm = containerViewModel { FoodsViewModel(it.repository) }
    val results by vm.results.collectAsStateWithLifecycle()
    var text by remember { mutableStateOf("") }

    Column(Modifier.fillMaxSize().padding(contentPadding)) {
        OutlinedTextField(
            value = text,
            onValueChange = {
                text = it
                vm.query.value = it
            },
            label = { Text("Cerca un alimento") },
            leadingIcon = { Icon(Icons.Default.Search, contentDescription = null) },
            singleLine = true,
            modifier = Modifier.fillMaxWidth().padding(16.dp),
        )
        if (results.isEmpty()) {
            EmptyHint(
                if (text.isBlank()) "Nessun alimento sul telefono: si scaricano dal PC con la sincronizzazione."
                else "Nessun alimento trovato per \"$text\".",
            )
        } else {
            LazyColumn {
                items(results, key = { it.food.id }) { item -> FoodRow(item, onClick = { onOpen(item.food.id) }) }
            }
        }
    }
}

class FoodDetailViewModel(repo: AppRepository, id: String) : ViewModel() {
    val food: StateFlow<FoodListItem?> = repo.observeFood(id)
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), null)
    val nutrients: StateFlow<List<NutrientLine>> = repo.observeFoodNutrients(id)
        .stateIn(viewModelScope, SharingStarted.WhileSubscribed(5_000), emptyList())
}

@Composable
fun FoodDetailScreen(id: String, contentPadding: PaddingValues) {
    val vm = containerViewModel(key = "food-$id") { FoodDetailViewModel(it.repository, id) }
    val item by vm.food.collectAsStateWithLifecycle()
    val nutrients by vm.nutrients.collectAsStateWithLifecycle()
    val food = item?.food

    if (food == null) {
        EmptyHint("Alimento non disponibile sul telefono.", Modifier.padding(contentPadding))
        return
    }
    LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(
        top = contentPadding.calculateTopPadding(), bottom = contentPadding.calculateBottomPadding() + 16.dp,
    )) {
        item {
            Column(Modifier.padding(16.dp)) {
                Text(food.name, style = MaterialTheme.typography.headlineSmall)
                item?.brandName?.let { Text(it, style = MaterialTheme.typography.titleMedium) }
                Text(
                    "Valori per ${formatNumber(food.quantity)} g/ml",
                    style = MaterialTheme.typography.bodyMedium,
                    color = MaterialTheme.colorScheme.onSurfaceVariant,
                    modifier = Modifier.padding(top = 8.dp),
                )
            }
        }
        if (nutrients.isEmpty()) {
            item { EmptyHint("Per questo alimento non ci sono valori nutrizionali.") }
        }
        items(nutrients, key = { it.nutrientId }) { line ->
            LabeledRow(line.name, "${formatNumber(line.quantity, 2)} ${line.unitAbbreviation.orEmpty()}".trim())
        }
        item {
            Text(
                "Aggiornato dal PC il ${formatDate(food.updatedAt)}",
                style = MaterialTheme.typography.bodySmall,
                color = MaterialTheme.colorScheme.onSurfaceVariant,
                modifier = Modifier.padding(16.dp),
            )
        }
    }
}
