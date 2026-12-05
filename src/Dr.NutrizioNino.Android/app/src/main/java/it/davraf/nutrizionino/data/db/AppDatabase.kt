package it.davraf.nutrizionino.data.db

import androidx.room.Database
import androidx.room.RoomDatabase

@Database(
    entities = [
        SectionEntity::class,
        UnitEntity::class,
        NutrientEntity::class,
        BrandEntity::class,
        FoodEntity::class,
        FoodNutrientEntity::class,
        RecipeEntity::class,
        RecipeIngredientEntity::class,
        RecipeNutrientEntity::class,
        DiaryEntryEntity::class,
        SyncStateEntity::class,
    ],
    version = 1,
    exportSchema = true,
)
abstract class AppDatabase : RoomDatabase() {
    abstract fun lookupDao(): LookupDao
    abstract fun foodDao(): FoodDao
    abstract fun diaryDao(): DiaryDao
    abstract fun recipeDao(): RecipeDao
    abstract fun syncStateDao(): SyncStateDao
}
