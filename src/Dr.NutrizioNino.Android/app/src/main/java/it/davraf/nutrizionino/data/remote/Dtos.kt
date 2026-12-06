package it.davraf.nutrizionino.data.remote

import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json

// Specchio del contratto C# Dr.NutrizioNino.Api.Models.SyncModels (JSON camelCase).
// Guid = stringa; DateTime UTC e DateTimeOffset = stringhe ISO 8601.

val AppJson = Json {
    ignoreUnknownKeys = true
    explicitNulls = false
    encodeDefaults = true
}

/** Pagina di un pull: [nextCursor] è opaco, null sull'ultima pagina. */
@Serializable
data class PageDto<T>(
    val items: List<T> = emptyList(),
    val page: Int = 0,
    val hasMore: Boolean = false,
    val nextCursor: String? = null,
    val serverTime: String,
)

@Serializable data class NutrientValueDto(val nutrientId: String, val quantity: Double, val unitOfMeasureId: String)

@Serializable
data class FoodDto(
    val id: String,
    val name: String,
    val quantity: Double,
    val unitOfMeasureId: String,
    val brandId: String? = null,
    val barcode: String? = null,
    val ownerId: String? = null,
    val nutrients: List<NutrientValueDto> = emptyList(),
    val updatedAt: String,
    val isDeleted: Boolean = false,
)

@Serializable data class RecipeIngredientDto(val foodId: String, val quantityGrams: Double)

@Serializable
data class RecipeDto(
    val id: String,
    val name: String,
    val weightGrams: Double,
    val unitOfMeasureId: String? = null,
    val ownerId: String? = null,
    val isNutritionStale: Boolean = false,
    val ingredients: List<RecipeIngredientDto> = emptyList(),
    val nutrients: List<NutrientValueDto> = emptyList(),
    val updatedAt: String,
    val isDeleted: Boolean = false,
)

@Serializable
data class DiaryEntryDto(
    val id: String,
    val eatenAt: String,
    val sectionId: String? = null,
    val foodId: String? = null,
    val foodName: String = "",
    val grams: Double = 0.0,
    val updatedAt: String,
    val isDeleted: Boolean = false,
)

@Serializable data class NamedLookupDto(val id: String, val name: String)
/** Sezione del pasto; startTime è "HH:mm:ss" (o "HH:mm") oppure null. */
@Serializable
data class SectionDto(val id: String, val name: String, val displayOrder: Int = 0, val startTime: String? = null)

@Serializable data class UnitDto(val id: String, val name: String, val abbreviation: String)
@Serializable data class NutrientDto(val id: String, val name: String, val defaultUnitOfMeasureId: String? = null, val positionOrder: Int = 0)

@Serializable
data class LookupsDto(
    val sections: List<SectionDto> = emptyList(),
    val units: List<UnitDto> = emptyList(),
    val nutrients: List<NutrientDto> = emptyList(),
    val brands: List<NamedLookupDto> = emptyList(),
    val serverTime: String,
)

@Serializable
data class DiaryChangeDto(
    val id: String,
    val eatenAt: String,
    val sectionId: String?,
    val foodId: String?,
    val foodName: String?,
    val grams: Double,
    val isDeleted: Boolean,
    val modifiedAt: String,
)

@Serializable data class DiaryPushRequest(val changes: List<DiaryChangeDto>)

@Serializable data class RecipeCreateDto(val id: String, val name: String, val ingredients: List<RecipeIngredientDto>)

@Serializable data class RecipePushRequest(val recipes: List<RecipeCreateDto>)

@Serializable data class PushItemResultDto(val id: String, val status: String, val error: String? = null)

@Serializable data class PushResultDto(val results: List<PushItemResultDto> = emptyList(), val serverTime: String? = null)
