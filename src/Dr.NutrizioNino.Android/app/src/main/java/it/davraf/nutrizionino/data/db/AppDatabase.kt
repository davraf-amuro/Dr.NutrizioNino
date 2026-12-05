package it.davraf.nutrizionino.data.db

import androidx.room.Database
import androidx.room.RoomDatabase
import androidx.room.migration.Migration
import androidx.sqlite.SQLiteConnection
import androidx.sqlite.execSQL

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
    version = 2,
    exportSchema = true,
)
abstract class AppDatabase : RoomDatabase() {
    abstract fun lookupDao(): LookupDao
    abstract fun foodDao(): FoodDao
    abstract fun diaryDao(): DiaryDao
    abstract fun recipeDao(): RecipeDao
    abstract fun syncStateDao(): SyncStateDao
}

/** Migrazione 1 -> 2: orario di inizio della sezione (secondi dalla mezzanotte, nullable). */
val MIGRATION_1_2 = object : Migration(1, 2) {
    override fun migrate(connection: SQLiteConnection) {
        connection.execSQL("ALTER TABLE `sections` ADD COLUMN `startSeconds` INTEGER")
    }
}
