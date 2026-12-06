package it.davraf.nutrizionino

import it.davraf.nutrizionino.data.db.RecipeEntity
import it.davraf.nutrizionino.data.db.isUnsyncedLocal
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test

class RecipeUnsyncedTest {
    private fun recipe(isLocal: Boolean, pending: Boolean, lastError: String?) = RecipeEntity(
        id = "r1",
        name = "Pasta",
        weightGrams = 100.0,
        unitId = null,
        ownerId = null,
        isNutritionStale = false,
        updatedAt = 0L,
        isLocal = isLocal,
        pending = pending,
        lastError = lastError,
    )

    @Test
    fun da_inviare_si_puo_eliminare() {
        assertTrue(recipe(isLocal = true, pending = true, lastError = null).isUnsyncedLocal())
    }

    @Test
    fun rifiutata_si_puo_eliminare() {
        assertTrue(recipe(isLocal = true, pending = false, lastError = "nome già usato").isUnsyncedLocal())
    }

    @Test
    fun accettata_dal_pc_non_si_elimina() {
        assertFalse(recipe(isLocal = true, pending = false, lastError = null).isUnsyncedLocal())
    }

    @Test
    fun ricetta_del_pc_non_si_elimina() {
        assertFalse(recipe(isLocal = false, pending = false, lastError = null).isUnsyncedLocal())
    }
}
