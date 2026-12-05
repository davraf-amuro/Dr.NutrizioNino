package it.davraf.nutrizionino.data

import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.SyncKeys
import it.davraf.nutrizionino.data.db.AppDatabase
import it.davraf.nutrizionino.data.db.DiaryEntryEntity
import it.davraf.nutrizionino.data.db.FoodEntity
import it.davraf.nutrizionino.data.db.FoodListItem
import it.davraf.nutrizionino.data.db.NutrientLine
import it.davraf.nutrizionino.data.db.RecipeEntity
import it.davraf.nutrizionino.data.db.RecipeIngredientEntity
import it.davraf.nutrizionino.data.db.isRejectedLocal
import it.davraf.nutrizionino.data.sync.Timestamps
import androidx.room.withTransaction
import it.davraf.nutrizionino.domain.DiaryGroup
import it.davraf.nutrizionino.domain.DiaryGrouping
import it.davraf.nutrizionino.domain.DiaryItem
import it.davraf.nutrizionino.domain.FoodNutrition
import it.davraf.nutrizionino.domain.IngredientInput
import it.davraf.nutrizionino.domain.NutrientAmount
import it.davraf.nutrizionino.domain.NutrientMath
import it.davraf.nutrizionino.domain.RecipeRules
import it.davraf.nutrizionino.domain.RecipeNutrition
import it.davraf.nutrizionino.domain.SectionRef
import kotlinx.coroutines.flow.Flow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.map
import java.time.LocalDate
import java.time.LocalDateTime
import java.time.LocalTime
import java.time.ZoneId
import java.util.UUID

/** Giornata del diario pronta per la UI. */
data class DiaryDay(val groups: List<DiaryGroup>, val totalKcal: Double, val entryCount: Int)

/** Esito del salvataggio di una ricetta sul telefono. */
sealed interface SaveRecipeResult {
    data class Saved(val id: String) : SaveRecipeResult
    /** Esiste già una ricetta locale con lo stesso nome (senza maiuscole). */
    data object NameTaken : SaveRecipeResult
    /** La ricetta da correggere non c'è più o non è una ricetta locale rifiutata. */
    data object NotEditable : SaveRecipeResult
    /** Ricetta fuori dai limiti (peso totale o numero di ingredienti). */
    data class OutOfLimits(val message: String) : SaveRecipeResult
}

/** Stato di sincronizzazione mostrato in modo discreto. */
data class SyncStatusInfo(val pendingCount: Int, val lastSuccessMillis: Long?, val lastStatus: String?)

data class IngredientLine(val foodId: String, val foodName: String, val grams: Double)

/** Nutrienti di una ricetta: totale sul peso e per 100 g. */
data class RecipeDetail(
    val recipe: RecipeEntity,
    val ingredients: List<IngredientLine>,
    val totals: List<NutrientLine>,
    val per100: List<NutrientLine>,
    /** True se i valori sono l'anteprima calcolata sul telefono (ricetta non ancora accettata dal PC). */
    val isLocalPreview: Boolean,
)

/** Accesso ai dati locali per la UI. Ogni modifica accoda una sincronizzazione ([onChanged]). */
class AppRepository(
    private val db: AppDatabase,
    private val onChanged: () -> Unit,
    private val clock: () -> Long = System::currentTimeMillis,
    private val zone: () -> ZoneId = { ZoneId.systemDefault() },
) {
    private val foodDao = db.foodDao()
    private val diaryDao = db.diaryDao()
    private val recipeDao = db.recipeDao()
    private val lookupDao = db.lookupDao()
    private val stateDao = db.syncStateDao()

    // ------------------------------------------------------------ alimenti

    fun searchFoods(query: String): Flow<List<FoodListItem>> =
        foodDao.search(query.trim(), Config.SEARCH_RESULTS_LIMIT)

    fun recentFoods(): Flow<List<FoodListItem>> = foodDao.recents(Config.RECENT_FOODS_COUNT)

    fun observeFood(id: String): Flow<FoodListItem?> = foodDao.observe(id)

    fun observeFoodNutrients(id: String): Flow<List<NutrientLine>> = foodDao.nutrientLines(id)

    fun observeFoodsLastUpdate(): Flow<Long?> = foodDao.observeLastUpdate()

    fun observeSections(): Flow<List<SectionRef>> =
        lookupDao.observeSections().map { list -> list.map { SectionRef(it.id, it.name, it.sortOrder, it.startSeconds?.let({ s -> LocalTime.ofSecondOfDay(s.toLong()) })) } }

    // ------------------------------------------------------------ diario

    fun observeDay(day: LocalDate): Flow<DiaryDay> {
        val z = zone()
        val from = day.atStartOfDay(z).toInstant().toEpochMilli()
        val to = day.plusDays(1).atStartOfDay(z).toInstant().toEpochMilli()
        return combine(
            diaryDao.observeDay(from, to),
            observeSections(),
            foodDao.observeLastUpdate(),
        ) { entries, sections, _ -> Triple(entries, sections, Unit) }.map { (entries, sections, _) ->
            val energy = foodDao.energyRows(Config.ENERGY_NUTRIENT_NAME, entries.mapNotNull { it.foodId }.distinct())
                .associateBy { it.foodId }
            val items = entries.map { e ->
                val row = e.foodId?.let { energy[it] }
                DiaryItem(
                    id = e.id,
                    sectionId = e.sectionId,
                    eatenAtMillis = e.eatenAtMillis,
                    foodName = e.foodName,
                    grams = e.grams,
                    kcal = row?.let { NutrientMath.kcal(it.value, it.referenceQuantity, it.unitAbbreviation, e.grams) },
                    isProvisional = e.foodId == null,
                    pending = e.pending,
                    lastError = e.lastError,
                )
            }
            DiaryDay(DiaryGrouping.group(items, sections), DiaryGrouping.totalKcal(items), items.size)
        }
    }

    suspend fun getEntry(id: String): DiaryEntryEntity? = diaryDao.get(id)

    suspend fun getFood(id: String): FoodEntity? = foodDao.get(id)

    /**
     * Aggiunge o corregge una voce. Con [food] nullo la voce è provvisoria e usa [provisionalName].
     * [existingId] nullo = nuova voce (UUID generato sul telefono).
     */
    suspend fun saveEntry(
        existingId: String?,
        day: LocalDate,
        time: LocalTime,
        sectionId: String?,
        food: FoodEntity?,
        provisionalName: String,
        grams: Double,
    ) {
        val z = zone()
        val at = LocalDateTime.of(day, time).atZone(z)
        val previous = existingId?.let { diaryDao.get(it) }
        diaryDao.upsert(
            DiaryEntryEntity(
                id = existingId ?: UUID.randomUUID().toString(),
                eatenAtMillis = at.toInstant().toEpochMilli(),
                offsetSeconds = at.offset.totalSeconds,
                sectionId = sectionId,
                foodId = food?.id,
                foodName = food?.name ?: provisionalName.trim().take(Config.DIARY_FOOD_NAME_MAX_LENGTH),
                grams = grams,
                isDeleted = false,
                modifiedAt = Timestamps.nextModified(clock(), previous?.modifiedAt),
                pending = true,
                lastError = null,
            ),
        )
        onChanged()
    }

    /** Eliminazione logica: la voce sparisce subito e la cancellazione viaggia verso il PC. */
    suspend fun deleteEntry(id: String) {
        val entry = diaryDao.get(id) ?: return
        diaryDao.upsert(entry.copy(isDeleted = true, pending = true, modifiedAt = Timestamps.nextModified(clock(), entry.modifiedAt), lastError = null))
        onChanged()
    }

    // ------------------------------------------------------------ ricette

    fun observeRecipes(): Flow<List<RecipeEntity>> = recipeDao.observeAll()

    fun observeRecipeDetail(id: String): Flow<RecipeDetail?> = combine(
        recipeDao.observe(id),
        recipeDao.observeIngredients(id),
        recipeDao.observeNutrients(id),
        foodDao.observeLastUpdate(),
    ) { recipe, ingredients, stored, _ -> Quad(recipe, ingredients, stored) }.map { (recipe, ingredients, stored) ->
        if (recipe == null) return@map null
        val foods = foodDao.foodsByIds(ingredients.map { it.foodId }.distinct()).associateBy { it.id }
        val lines = ingredients.map { IngredientLine(it.foodId, foods[it.foodId]?.name ?: "Alimento non disponibile", it.grams) }
        val useLocal = recipe.pending || stored.isEmpty()
        val nutrition = if (useLocal) {
            computeNutrition(ingredients.map { it.foodId to it.grams })
        } else {
            RecipeNutrition(recipe.weightGrams, stored.associate { it.nutrientId to NutrientAmount(it.quantity, it.unitId) })
        }
        RecipeDetail(recipe, lines, toLines(nutrition.nutrients), toLines(nutrition.per100()), useLocal)
    }

    private data class Quad<A, B, C>(val a: A, val b: B, val c: C)

    /** Anteprima locale: valore per 100 × grammi/100, sommato; peso = somma dei grammi. */
    suspend fun computeNutrition(items: List<Pair<String, Double>>): RecipeNutrition {
        val ids = items.map { it.first }.distinct()
        if (ids.isEmpty()) return RecipeNutrition(0.0, emptyMap())
        val foods = foodDao.foodsByIds(ids).associateBy { it.id }
        val nutrients = foodDao.nutrientsOf(ids).groupBy { it.foodId }
        val inputs = items.mapNotNull { (foodId, grams) ->
            val food = foods[foodId] ?: return@mapNotNull null
            val map = nutrients[foodId].orEmpty().associate { it.nutrientId to NutrientAmount(it.quantity, it.unitId) }
            IngredientInput(grams, FoodNutrition(food.quantity, map))
        }
        val result = NutrientMath.recipe(inputs)
        // Il peso conta anche gli ingredienti il cui alimento non è più sul telefono.
        return result.copy(weightGrams = items.sumOf { it.second })
    }

    suspend fun toLines(nutrients: Map<String, NutrientAmount>): List<NutrientLine> {
        if (nutrients.isEmpty()) return emptyList()
        val catalog = lookupDao.nutrients().associateBy { it.id }
        val units = lookupDao.units().associateBy { it.id }
        return nutrients.mapNotNull { (id, amount) ->
            val n = catalog[id] ?: return@mapNotNull null
            NutrientLine(id, n.name, amount.quantity, units[amount.unitId]?.abbreviation, n.positionOrder)
        }.sortedBy { it.positionOrder }
    }

    /**
     * Salva una ricetta sul telefono. Con [editingId] nullo è SEMPRE una ricetta nuova (nuovo UUID): il telefono
     * non sovrascrive mai ricette del PC. Con [editingId] si corregge una ricetta locale rifiutata dal PC
     * (stesso id, di nuovo in outbox, errore azzerato).
     */
    suspend fun saveRecipe(editingId: String?, name: String, ingredients: List<Pair<String, Double>>): SaveRecipeResult {
        val cleanName = name.trim().take(Config.RECIPE_NAME_MAX_LENGTH)
        val merged = RecipeRules.mergeIngredients(ingredients)
        val totalGrams = merged.sumOf { it.second }
        RecipeRules.limitError(merged.size, totalGrams)?.let { return SaveRecipeResult.OutOfLimits(it) }
        val others = recipeDao.idsAndNames().filter { it.id != editingId }.map { it.name }
        if (RecipeRules.nameExists(cleanName, others)) return SaveRecipeResult.NameTaken
        val previous = editingId?.let { recipeDao.get(it) }
        if (editingId != null && (previous == null || !previous.isRejectedLocal())) return SaveRecipeResult.NotEditable
        val id = editingId ?: UUID.randomUUID().toString()
        db.withTransaction {
            recipeDao.upsert(
                RecipeEntity(
                    id = id,
                    name = cleanName,
                    weightGrams = totalGrams,
                    unitId = null,
                    ownerId = null,
                    isNutritionStale = false,
                    updatedAt = Timestamps.nextModified(clock(), previous?.updatedAt),
                    isLocal = true,
                    pending = true,
                    lastError = null,
                ),
            )
            recipeDao.deleteIngredients(id)
            recipeDao.insertIngredients(merged.mapIndexed { i, (foodId, grams) -> RecipeIngredientEntity(id, i, foodId, grams) })
        }
        onChanged()
        return SaveRecipeResult.Saved(id)
    }

    /** Elimina una ricetta rifiutata dal PC: solo sul telefono, nessuna chiamata al server. Ritorna false se non applicabile. */
    suspend fun deleteRejectedRecipe(id: String): Boolean {
        val recipe = recipeDao.get(id) ?: return false
        if (!recipe.isRejectedLocal()) return false
        db.withTransaction {
            recipeDao.deleteIngredients(id)
            recipeDao.deleteNutrients(id)
            recipeDao.delete(id)
        }
        return true
    }

    suspend fun recipeNames(): List<String> = recipeDao.idsAndNames().map { it.name }

    suspend fun recipeIngredientsOf(id: String): List<IngredientLine> {
        val ingredients = recipeDao.ingredients(id)
        val foods = foodDao.foodsByIds(ingredients.map { it.foodId }.distinct()).associateBy { it.id }
        return ingredients.map { IngredientLine(it.foodId, foods[it.foodId]?.name ?: "Alimento non disponibile", it.grams) }
    }

    suspend fun getRecipe(id: String): RecipeEntity? = recipeDao.get(id)

    // ------------------------------------------------------------ stato sync

    fun observeSyncStatus(): Flow<SyncStatusInfo> = combine(
        stateDao.observeAll(),
        diaryDao.observePendingCount(),
        recipeDao.observePendingCount(),
    ) { state, diaryPending, recipePending ->
        val map = state.associate { it.key to it.value }
        SyncStatusInfo(
            pendingCount = diaryPending + recipePending,
            lastSuccessMillis = map[SyncKeys.LAST_SUCCESS]?.toLongOrNull(),
            lastStatus = map[SyncKeys.LAST_STATUS],
        )
    }
}
