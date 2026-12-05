package it.davraf.nutrizionino.data.db

import androidx.room.Dao
import androidx.room.Embedded
import androidx.room.Insert
import androidx.room.OnConflictStrategy
import androidx.room.Query
import kotlinx.coroutines.flow.Flow

/** Alimento con il nome della marca, per elenchi e ricerche. */
data class FoodListItem(
    @Embedded val food: FoodEntity,
    val brandName: String?,
)

/** Valore dell'energia di un alimento (riga "Energia"), con la sua quantità di riferimento. */
data class EnergyRow(
    val foodId: String,
    val value: Double,
    val referenceQuantity: Double,
    val unitAbbreviation: String?,
)

/** Riga della scheda nutrienti di un alimento, già ordinata come il catalogo. */
data class NutrientLine(
    val nutrientId: String,
    val name: String,
    val quantity: Double,
    val unitAbbreviation: String?,
    val positionOrder: Int,
)

/** Id e nome di una ricetta, per i controlli sui nomi. */
data class RecipeIdName(val id: String, val name: String)

@Dao
interface LookupDao {
    @Query("SELECT * FROM sections ORDER BY sortOrder") fun observeSections(): Flow<List<SectionEntity>>
    @Query("SELECT * FROM sections ORDER BY sortOrder") suspend fun sections(): List<SectionEntity>
    @Query("SELECT * FROM units") suspend fun units(): List<UnitEntity>
    @Query("SELECT * FROM nutrients ORDER BY positionOrder") suspend fun nutrients(): List<NutrientEntity>

    @Query("DELETE FROM sections") suspend fun clearSections()
    @Query("DELETE FROM units") suspend fun clearUnits()
    @Query("DELETE FROM nutrients") suspend fun clearNutrients()
    @Query("DELETE FROM brands") suspend fun clearBrands()

    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertSections(items: List<SectionEntity>)
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertUnits(items: List<UnitEntity>)
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertNutrients(items: List<NutrientEntity>)
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertBrands(items: List<BrandEntity>)
}

@Dao
interface FoodDao {
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun upsert(food: FoodEntity)
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertNutrients(items: List<FoodNutrientEntity>)
    @Query("DELETE FROM food_nutrients WHERE foodId = :foodId") suspend fun deleteNutrientsOf(foodId: String)
    @Query("DELETE FROM foods WHERE id = :foodId") suspend fun deleteFood(foodId: String)

    @Query(
        "SELECT f.*, b.name AS brandName FROM foods f LEFT JOIN brands b ON b.id = f.brandId " +
            "WHERE f.name LIKE '%' || :query || '%' OR b.name LIKE '%' || :query || '%' " +
            "ORDER BY f.name COLLATE NOCASE LIMIT :limit",
    )
    fun search(query: String, limit: Int): Flow<List<FoodListItem>>

    /** Alimenti usati di recente nel diario (non eliminati), dal più recente. */
    @Query(
        "SELECT f.*, b.name AS brandName FROM foods f LEFT JOIN brands b ON b.id = f.brandId " +
            "JOIN (SELECT foodId, MAX(eatenAtMillis) AS lastUsed FROM diary_entries " +
            "WHERE foodId IS NOT NULL AND isDeleted = 0 GROUP BY foodId ORDER BY lastUsed DESC LIMIT :limit) r " +
            "ON r.foodId = f.id ORDER BY r.lastUsed DESC",
    )
    fun recents(limit: Int): Flow<List<FoodListItem>>

    @Query(
        "SELECT f.*, b.name AS brandName FROM foods f LEFT JOIN brands b ON b.id = f.brandId WHERE f.id = :id",
    )
    fun observe(id: String): Flow<FoodListItem?>

    @Query("SELECT * FROM foods WHERE id = :id") suspend fun get(id: String): FoodEntity?

    @Query(
        "SELECT fn.nutrientId AS nutrientId, n.name AS name, fn.quantity AS quantity, " +
            "u.abbreviation AS unitAbbreviation, n.positionOrder AS positionOrder " +
            "FROM food_nutrients fn JOIN nutrients n ON n.id = fn.nutrientId " +
            "LEFT JOIN units u ON u.id = fn.unitId WHERE fn.foodId = :foodId ORDER BY n.positionOrder",
    )
    fun nutrientLines(foodId: String): Flow<List<NutrientLine>>

    @Query("SELECT * FROM food_nutrients WHERE foodId IN (:foodIds)")
    suspend fun nutrientsOf(foodIds: List<String>): List<FoodNutrientEntity>

    @Query("SELECT * FROM foods WHERE id IN (:ids)") suspend fun foodsByIds(ids: List<String>): List<FoodEntity>

    @Query(
        "SELECT fn.foodId AS foodId, fn.quantity AS value, f.quantity AS referenceQuantity, " +
            "u.abbreviation AS unitAbbreviation FROM food_nutrients fn " +
            "JOIN foods f ON f.id = fn.foodId JOIN nutrients n ON n.id = fn.nutrientId " +
            "LEFT JOIN units u ON u.id = fn.unitId " +
            "WHERE n.name = :energyName COLLATE NOCASE AND fn.foodId IN (:foodIds)",
    )
    suspend fun energyRows(energyName: String, foodIds: List<String>): List<EnergyRow>

    @Query("SELECT MAX(updatedAt) FROM foods") fun observeLastUpdate(): Flow<Long?>
}

@Dao
interface DiaryDao {
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun upsert(entry: DiaryEntryEntity)

    @Query("SELECT * FROM diary_entries WHERE id = :id") suspend fun get(id: String): DiaryEntryEntity?

    @Query(
        "SELECT * FROM diary_entries WHERE isDeleted = 0 AND eatenAtMillis >= :fromMillis " +
            "AND eatenAtMillis < :toMillis ORDER BY eatenAtMillis",
    )
    fun observeDay(fromMillis: Long, toMillis: Long): Flow<List<DiaryEntryEntity>>

    @Query("SELECT * FROM diary_entries WHERE pending = 1 ORDER BY modifiedAt LIMIT :limit")
    suspend fun pending(limit: Int): List<DiaryEntryEntity>

    @Query("SELECT COUNT(*) FROM diary_entries WHERE pending = 1") fun observePendingCount(): Flow<Int>

    /** Toglie dall'outbox solo se la voce non è stata modificata di nuovo nel frattempo. */
    @Query(
        "UPDATE diary_entries SET pending = 0, lastError = :error WHERE id = :id AND modifiedAt = :modifiedAt",
    )
    suspend fun clearPending(id: String, modifiedAt: Long, error: String?): Int

    @Query("DELETE FROM diary_entries WHERE id = :id AND modifiedAt = :modifiedAt")
    suspend fun deleteIfUnchanged(id: String, modifiedAt: Long): Int

    @Query("DELETE FROM diary_entries WHERE id = :id") suspend fun delete(id: String)
}

@Dao
interface RecipeDao {
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun upsert(recipe: RecipeEntity)
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertIngredients(items: List<RecipeIngredientEntity>)
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun insertNutrients(items: List<RecipeNutrientEntity>)

    @Query("DELETE FROM recipe_ingredients WHERE recipeId = :id") suspend fun deleteIngredients(id: String)
    @Query("DELETE FROM recipe_nutrients WHERE recipeId = :id") suspend fun deleteNutrients(id: String)
    @Query("DELETE FROM recipes WHERE id = :id") suspend fun delete(id: String)

    @Query("SELECT * FROM recipes ORDER BY name COLLATE NOCASE") fun observeAll(): Flow<List<RecipeEntity>>
    @Query("SELECT * FROM recipes WHERE id = :id") fun observe(id: String): Flow<RecipeEntity?>
    @Query("SELECT * FROM recipes WHERE id = :id") suspend fun get(id: String): RecipeEntity?

    @Query("SELECT * FROM recipe_ingredients WHERE recipeId = :id ORDER BY position")
    suspend fun ingredients(id: String): List<RecipeIngredientEntity>

    @Query("SELECT * FROM recipe_ingredients WHERE recipeId = :id ORDER BY position")
    fun observeIngredients(id: String): Flow<List<RecipeIngredientEntity>>

    @Query("SELECT * FROM recipe_nutrients WHERE recipeId = :id")
    fun observeNutrients(id: String): Flow<List<RecipeNutrientEntity>>

    @Query("SELECT * FROM recipes WHERE pending = 1 ORDER BY updatedAt LIMIT :limit")
    suspend fun pending(limit: Int): List<RecipeEntity>

    @Query("SELECT COUNT(*) FROM recipes WHERE pending = 1") fun observePendingCount(): Flow<Int>

    /** Toglie dall'outbox solo se la ricetta non è stata modificata di nuovo nel frattempo; ritorna le righe toccate. */
    @Query("UPDATE recipes SET pending = 0, lastError = :error WHERE id = :id AND updatedAt = :updatedAt")
    suspend fun clearPending(id: String, updatedAt: Long, error: String?): Int

    @Query("SELECT id, name FROM recipes") suspend fun idsAndNames(): List<RecipeIdName>
}

@Dao
interface SyncStateDao {
    @Insert(onConflict = OnConflictStrategy.REPLACE) suspend fun put(state: SyncStateEntity)
    @Query("SELECT value FROM sync_state WHERE `key` = :key") suspend fun get(key: String): String?
    @Query("DELETE FROM sync_state WHERE `key` = :key") suspend fun remove(key: String)
    @Query("SELECT * FROM sync_state") fun observeAll(): Flow<List<SyncStateEntity>>
}
