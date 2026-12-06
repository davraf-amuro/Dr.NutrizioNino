package it.davraf.nutrizionino.data.db

import androidx.room.Entity
import androidx.room.Index
import androidx.room.PrimaryKey

// Gli ID sono UUID in forma di stringa (come nel contratto JSON). Le date sono epoch millisecondi UTC.

@Entity(tableName = "sections")
data class SectionEntity(
    @PrimaryKey val id: String,
    val name: String,
    /** Ordine di visualizzazione (displayOrder del server). */
    val sortOrder: Int,
    /** Orario di inizio in secondi dalla mezzanotte (0..86399); null = sezione senza orario. */
    val startSeconds: Int? = null,
)

@Entity(tableName = "units")
data class UnitEntity(@PrimaryKey val id: String, val name: String, val abbreviation: String)

@Entity(tableName = "nutrients")
data class NutrientEntity(
    @PrimaryKey val id: String,
    val name: String,
    val defaultUnitId: String?,
    val positionOrder: Int,
)

@Entity(tableName = "brands")
data class BrandEntity(@PrimaryKey val id: String, val name: String)

@Entity(tableName = "foods", indices = [Index("name")])
data class FoodEntity(
    @PrimaryKey val id: String,
    val name: String,
    /** Quantità di riferimento dei nutrienti (di norma 100 g/ml). */
    val quantity: Double,
    val unitId: String,
    val brandId: String?,
    val barcode: String?,
    val ownerId: String?,
    val updatedAt: Long,
)

@Entity(tableName = "food_nutrients", primaryKeys = ["foodId", "nutrientId"])
data class FoodNutrientEntity(
    val foodId: String,
    val nutrientId: String,
    val quantity: Double,
    val unitId: String,
)

@Entity(tableName = "recipes", indices = [Index("pending")])
data class RecipeEntity(
    @PrimaryKey val id: String,
    val name: String,
    val weightGrams: Double,
    val unitId: String?,
    val ownerId: String?,
    val isNutritionStale: Boolean,
    val updatedAt: Long,
    /** Creata sul telefono. */
    val isLocal: Boolean,
    /** In outbox: ancora da inviare al PC. */
    val pending: Boolean,
    val lastError: String?,
)

/**
 * Ricetta creata sul telefono e rifiutata dal PC (mai confermata): si può correggere e reinviare, oppure eliminare in locale.
 * Una ricetta accettata azzera sempre lastError, quindi lo schema attuale basta a distinguerla.
 */
fun RecipeEntity.isRejectedLocal(): Boolean = isLocal && !pending && lastError != null

/** Ricetta creata sul telefono e mai arrivata al PC (ancora da inviare oppure rifiutata): si può eliminare in locale. */
fun RecipeEntity.isUnsyncedLocal(): Boolean = isLocal && (pending || isRejectedLocal())

@Entity(tableName = "recipe_ingredients", primaryKeys = ["recipeId", "position"])
data class RecipeIngredientEntity(
    val recipeId: String,
    val position: Int,
    val foodId: String,
    val grams: Double,
)

@Entity(tableName = "recipe_nutrients", primaryKeys = ["recipeId", "nutrientId"])
data class RecipeNutrientEntity(
    val recipeId: String,
    val nutrientId: String,
    val quantity: Double,
    val unitId: String,
)

@Entity(tableName = "diary_entries", indices = [Index("eatenAtMillis"), Index("pending")])
data class DiaryEntryEntity(
    @PrimaryKey val id: String,
    val eatenAtMillis: Long,
    /** Offset UTC (secondi) con cui l'istante va inviato al PC. */
    val offsetSeconds: Int,
    val sectionId: String?,
    /** Null = voce provvisoria a testo libero. */
    val foodId: String?,
    val foodName: String,
    val grams: Double,
    val isDeleted: Boolean,
    /** Istante UTC dell'ultima modifica locale (decide l'ultima modifica sul server). */
    val modifiedAt: Long,
    /** In outbox: modifica non ancora accettata dal PC. */
    val pending: Boolean,
    /** Motivo del rifiuto da parte del PC, se la voce è stata rifiutata. */
    val lastError: String?,
)

@Entity(tableName = "sync_state")
data class SyncStateEntity(@PrimaryKey val key: String, val value: String)
