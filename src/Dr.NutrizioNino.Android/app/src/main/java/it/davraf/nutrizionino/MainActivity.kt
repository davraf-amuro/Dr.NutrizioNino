package it.davraf.nutrizionino

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.foundation.layout.PaddingValues
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.filled.ArrowBack
import androidx.compose.material.icons.automirrored.filled.List
import androidx.compose.material.icons.filled.DateRange
import androidx.compose.material.icons.filled.Search
import androidx.compose.material.icons.filled.Settings
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.Icon
import androidx.compose.material3.IconButton
import androidx.compose.material3.NavigationBar
import androidx.compose.material3.NavigationBarItem
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.navigation.NavGraph.Companion.findStartDestination
import androidx.navigation.NavType
import androidx.navigation.compose.NavHost
import androidx.navigation.compose.composable
import androidx.navigation.compose.currentBackStackEntryAsState
import androidx.navigation.compose.rememberNavController
import androidx.navigation.navArgument
import it.davraf.nutrizionino.ui.NutrizioNinoTheme
import it.davraf.nutrizionino.ui.diary.DiaryScreen
import it.davraf.nutrizionino.ui.diary.EntryEditorScreen
import it.davraf.nutrizionino.ui.foods.FoodDetailScreen
import it.davraf.nutrizionino.ui.foods.FoodsScreen
import it.davraf.nutrizionino.ui.recipes.RecipeDetailScreen
import it.davraf.nutrizionino.ui.recipes.RecipeEditorScreen
import it.davraf.nutrizionino.ui.recipes.RecipesScreen
import it.davraf.nutrizionino.ui.settings.SettingsScreen
import java.time.LocalDate

private object Routes {
    const val DIARY = "diary"
    const val FOODS = "foods"
    const val RECIPES = "recipes"
    const val SETTINGS = "settings"
    const val FOOD = "food/{id}"
    const val ENTRY = "entry/{day}?id={id}"
    const val RECIPE = "recipe/{id}"
    const val RECIPE_EDITOR = "recipe-editor?copyFrom={copyFrom}&edit={edit}"

    fun food(id: String) = "food/$id"
    fun entry(day: LocalDate, id: String? = null) = "entry/$day" + if (id != null) "?id=$id" else ""
    fun recipe(id: String) = "recipe/$id"
    fun recipeEditor(copyFrom: String? = null, edit: String? = null) = when {
        copyFrom != null -> "recipe-editor?copyFrom=$copyFrom"
        edit != null -> "recipe-editor?edit=$edit"
        else -> "recipe-editor"
    }
}

private data class Tab(val route: String, val label: String, val icon: ImageVector)

private val tabs = listOf(
    Tab(Routes.DIARY, "Diario", Icons.Default.DateRange),
    Tab(Routes.FOODS, "Alimenti", Icons.Default.Search),
    Tab(Routes.RECIPES, "Ricette", Icons.AutoMirrored.Filled.List),
    Tab(Routes.SETTINGS, "Impostazioni", Icons.Default.Settings),
)

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent { NutrizioNinoTheme { AppRoot() } }
    }
}

private fun titleFor(route: String?): String = when {
    route == null -> "NutrizioNino"
    route.startsWith("entry") -> "Voce del diario"
    route.startsWith("food/") -> "Alimento"
    route.startsWith("recipe-editor") -> "Ricetta"
    route.startsWith("recipe/") -> "Ricetta"
    else -> tabs.firstOrNull { it.route == route }?.label ?: "NutrizioNino"
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
private fun AppRoot() {
    val nav = rememberNavController()
    val backStack by nav.currentBackStackEntryAsState()
    val route = backStack?.destination?.route
    val isTab = tabs.any { it.route == route }

    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(titleFor(route)) },
                navigationIcon = {
                    if (!isTab) {
                        IconButton(onClick = { nav.popBackStack() }) {
                            Icon(Icons.AutoMirrored.Filled.ArrowBack, contentDescription = "Indietro")
                        }
                    }
                },
            )
        },
        bottomBar = {
            if (isTab) {
                NavigationBar {
                    tabs.forEach { tab ->
                        NavigationBarItem(
                            selected = route == tab.route,
                            onClick = {
                                nav.navigate(tab.route) {
                                    popUpTo(nav.graph.findStartDestination().id) { saveState = true }
                                    launchSingleTop = true
                                    restoreState = true
                                }
                            },
                            icon = { Icon(tab.icon, contentDescription = null) },
                            label = { Text(tab.label) },
                        )
                    }
                }
            }
        },
    ) { padding: PaddingValues ->
        NavHost(nav, startDestination = Routes.DIARY) {
            composable(Routes.DIARY) {
                DiaryScreen(
                    onAdd = { day -> nav.navigate(Routes.entry(day)) },
                    onEdit = { id, day -> nav.navigate(Routes.entry(day, id)) },
                    contentPadding = padding,
                )
            }
            composable(Routes.FOODS) { FoodsScreen(onOpen = { nav.navigate(Routes.food(it)) }, contentPadding = padding) }
            composable(Routes.RECIPES) {
                RecipesScreen(onOpen = { nav.navigate(Routes.recipe(it)) }, onNew = { nav.navigate(Routes.recipeEditor()) }, contentPadding = padding)
            }
            composable(Routes.SETTINGS) { SettingsScreen(padding) }
            composable(Routes.FOOD, listOf(navArgument("id") { type = NavType.StringType })) { entry ->
                FoodDetailScreen(entry.arguments?.getString("id").orEmpty(), padding)
            }
            composable(
                Routes.ENTRY,
                listOf(
                    navArgument("day") { type = NavType.StringType },
                    navArgument("id") { type = NavType.StringType; nullable = true; defaultValue = null },
                ),
            ) { entry ->
                val day = runCatching { LocalDate.parse(entry.arguments?.getString("day")) }.getOrDefault(LocalDate.now())
                EntryEditorScreen(day, entry.arguments?.getString("id"), onClose = { nav.popBackStack() }, contentPadding = padding)
            }
            composable(Routes.RECIPE, listOf(navArgument("id") { type = NavType.StringType })) { entry ->
                RecipeDetailScreen(
                    entry.arguments?.getString("id").orEmpty(),
                    onCopy = { nav.navigate(Routes.recipeEditor(copyFrom = it)) },
                    onEdit = { nav.navigate(Routes.recipeEditor(edit = it)) },
                    onDeleted = { nav.popBackStack() },
                    contentPadding = padding,
                )
            }
            composable(
                Routes.RECIPE_EDITOR,
                listOf(
                    navArgument("copyFrom") { type = NavType.StringType; nullable = true; defaultValue = null },
                    navArgument("edit") { type = NavType.StringType; nullable = true; defaultValue = null },
                ),
            ) { entry ->
                RecipeEditorScreen(
                    copyFromId = entry.arguments?.getString("copyFrom"),
                    editId = entry.arguments?.getString("edit"),
                    onSaved = { id ->
                        nav.navigate(Routes.recipe(id)) { popUpTo(Routes.RECIPES) }
                    },
                    onClose = { nav.popBackStack() },
                    contentPadding = padding,
                )
            }
        }
    }
}
