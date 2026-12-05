package it.davraf.nutrizionino

import it.davraf.nutrizionino.domain.GramsRules
import it.davraf.nutrizionino.domain.RecipeRules
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test

class RecipeRulesTest {
    @Test
    fun nome_copia_semplice_e_con_collisioni() {
        assertEquals("Pasta (copia)", RecipeRules.suggestCopyName("Pasta", listOf("Pasta")))
        assertEquals("Pasta (copia 2)", RecipeRules.suggestCopyName("Pasta", listOf("Pasta", "Pasta (copia)")))
        assertEquals("Pasta (copia 3)", RecipeRules.suggestCopyName("Pasta", listOf("Pasta (copia)", "Pasta (copia 2)")))
    }

    @Test
    fun confronto_senza_maiuscole_e_spazi() {
        assertEquals("Pasta (copia 2)", RecipeRules.suggestCopyName("Pasta", listOf("  PASTA (COPIA) ")))
        assertTrue(RecipeRules.nameExists(" pasta ", listOf("PASTA")))
        assertFalse(RecipeRules.nameExists("Riso", listOf("PASTA")))
    }

    @Test
    fun tronca_la_base_e_rispetta_il_limite() {
        val base = "x".repeat(50)
        val first = RecipeRules.suggestCopyName(base, emptyList())
        assertEquals(50, first.length)
        assertTrue(first.endsWith(" (copia)"))
        val second = RecipeRules.suggestCopyName(base, listOf(first))
        assertEquals(50, second.length)
        assertTrue(second.endsWith(" (copia 2)"))
        val many = (2..10).map { RecipeRules.suggestCopyName(base, listOf(first)) }
        assertTrue(many.all { it.length <= Config.RECIPE_NAME_MAX_LENGTH })
    }

    @Test
    fun limiti_della_ricetta() {
        assertNull(RecipeRules.limitError(100, 9999.99))
        assertNotNull(RecipeRules.limitError(101, 10.0))
        assertNotNull(RecipeRules.limitError(2, 10000.0))
        assertNotNull(RecipeRules.limitError(2, 9999.995))
        assertNull(RecipeRules.limitError(2, 9999.989))
    }

    @Test
    fun alimento_duplicato_somma_i_grammi() {
        val merged = RecipeRules.mergeIngredients(listOf("a" to 100.0, "b" to 50.0, "a" to 25.5))
        assertEquals(listOf("a" to 125.5, "b" to 50.0), merged)
        assertEquals("150", RecipeRules.addGramsText("100", "50"))
        assertEquals("12.75", RecipeRules.addGramsText("10,5", "2.25"))
        assertEquals("100", RecipeRules.addGramsText("100", ""))
        assertEquals("30", RecipeRules.addGramsText("", "30"))
    }

    @Test
    fun grammi_del_diario() {
        assertNull(GramsRules.parseDiary("0"))
        assertNull(GramsRules.parseDiary("0,05"))
        assertEquals(0.1, GramsRules.parseDiary("0,1")!!, 0.0)
        assertEquals(5000.0, GramsRules.parseDiary("5000")!!, 0.0)
        assertNull(GramsRules.parseDiary("5000,1"))
        assertNull(GramsRules.parseDiary("abc"))
        assertNull(GramsRules.diaryError(""))
        assertNull(GramsRules.diaryError("120"))
        assertEquals(GramsRules.MSG_DIARY_RANGE, GramsRules.diaryError("6000"))
    }
}
