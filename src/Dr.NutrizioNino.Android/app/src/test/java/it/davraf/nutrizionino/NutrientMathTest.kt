package it.davraf.nutrizionino

import it.davraf.nutrizionino.domain.FoodNutrition
import it.davraf.nutrizionino.domain.IngredientInput
import it.davraf.nutrizionino.domain.NutrientAmount
import it.davraf.nutrizionino.domain.NutrientMath
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class NutrientMathTest {
    private val kcal = "n-kcal"
    private val protein = "n-prot"
    private val g = "u-g"

    private fun food(reference: Double, kcalValue: Double, proteinValue: Double?) = FoodNutrition(
        reference,
        buildMap {
            put(kcal, NutrientAmount(kcalValue, "u-kcal"))
            if (proteinValue != null) put(protein, NutrientAmount(proteinValue, g))
        },
    )

    @Test
    fun ricetta_somma_valori_per_100_per_grammi_diviso_100() {
        val result = NutrientMath.recipe(
            listOf(
                IngredientInput(200.0, food(100.0, 350.0, 12.0)), // 700 kcal, 24 g
                IngredientInput(50.0, food(100.0, 600.0, null)), // 300 kcal
            ),
        )
        assertEquals(250.0, result.weightGrams, 1e-9)
        assertEquals(1000.0, result.nutrients.getValue(kcal).quantity, 1e-9)
        assertEquals(24.0, result.nutrients.getValue(protein).quantity, 1e-9)
    }

    @Test
    fun per100_riporta_i_valori_al_peso_della_ricetta() {
        val result = NutrientMath.recipe(listOf(IngredientInput(250.0, food(100.0, 400.0, 10.0))))
        assertEquals(400.0, result.per100().getValue(kcal).quantity, 1e-9)
    }

    @Test
    fun quantita_di_riferimento_diversa_da_100_e_rispettata() {
        val result = NutrientMath.recipe(listOf(IngredientInput(30.0, food(50.0, 200.0, null))))
        assertEquals(120.0, result.nutrients.getValue(kcal).quantity, 1e-9)
    }

    @Test
    fun ricetta_vuota_non_ha_valori() {
        val result = NutrientMath.recipe(emptyList())
        assertEquals(0.0, result.weightGrams, 0.0)
        assertTrue(result.nutrients.isEmpty())
        assertTrue(result.per100().isEmpty())
    }

    @Test
    fun kcal_converte_i_kj() {
        assertEquals(100.0, NutrientMath.kcal(418.4, 100.0, "kJ", 100.0), 1e-9)
        assertEquals(150.0, NutrientMath.kcal(300.0, 100.0, "kcal", 50.0), 1e-9)
        assertEquals(0.0, NutrientMath.kcal(300.0, 0.0, "kcal", 50.0), 0.0)
    }
}
