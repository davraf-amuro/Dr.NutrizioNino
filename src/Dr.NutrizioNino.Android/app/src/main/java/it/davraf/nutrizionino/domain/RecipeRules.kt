package it.davraf.nutrizionino.domain

import it.davraf.nutrizionino.Config
import java.math.BigDecimal
import java.math.RoundingMode

/** Regole pure sulle ricette create sul telefono (allineate alla validazione del server). */
object RecipeRules {
    const val COPY_WORD = "copia"
    const val MSG_NAME_TAKEN = "Esiste già una ricetta con questo nome"

    private fun key(name: String) = name.trim().lowercase()

    /** Nome già usato da una ricetta locale: confronto senza maiuscole e senza spazi ai lati. */
    fun nameExists(name: String, existing: Collection<String>): Boolean {
        val k = key(name)
        return existing.any { key(it) == k }
    }

    /**
     * Nome proposto per una copia: "<base> (copia)", poi "(copia 2)", "(copia 3)"...
     * La base viene troncata perché nome + suffisso stiano nel limite di lunghezza.
     */
    fun suggestCopyName(base: String, existing: Collection<String>, maxLength: Int = Config.RECIPE_NAME_MAX_LENGTH): String {
        val trimmed = base.trim()
        var n = 1
        while (true) {
            val suffix = if (n == 1) " ($COPY_WORD)" else " ($COPY_WORD $n)"
            val candidate = trimmed.take((maxLength - suffix.length).coerceAtLeast(0)).trimEnd() + suffix
            if (!nameExists(candidate, existing)) return candidate
            n++
        }
    }

    /** Messaggio di errore sui limiti della ricetta, oppure null se rientra. */
    fun limitError(ingredientCount: Int, totalGrams: Double): String? = when {
        ingredientCount > Config.RECIPE_MAX_INGREDIENTS ->
            "Troppi ingredienti: al massimo ${Config.RECIPE_MAX_INGREDIENTS}"
        BigDecimal.valueOf(totalGrams).setScale(2, RoundingMode.HALF_UP) > BigDecimal.valueOf(Config.RECIPE_MAX_WEIGHT_GRAMS) ->
            "Peso totale troppo alto: al massimo 9999,99 g"
        else -> null
    }

    /** Unisce gli ingredienti con lo stesso alimento sommando i grammi; l'ordine è quello della prima comparsa. */
    fun mergeIngredients(items: List<Pair<String, Double>>): List<Pair<String, Double>> {
        val merged = LinkedHashMap<String, Double>()
        for ((foodId, grams) in items) merged[foodId] = (merged[foodId] ?: 0.0) + grams
        return merged.map { it.key to it.value }
    }

    /** Somma i grammi di una riga già presente con quelli aggiunti (testo vuoto o non valido = 0). */
    fun addGramsText(existing: String, added: String): String {
        val a = GramsRules.parse(existing) ?: 0.0
        val b = GramsRules.parse(added) ?: 0.0
        if (b == 0.0) return existing
        return BigDecimal.valueOf(a + b).setScale(2, RoundingMode.HALF_UP).stripTrailingZeros().toPlainString()
    }
}

/** Lettura e limiti dei grammi digitati. */
object GramsRules {
    const val MSG_DIARY_RANGE = "Inserisci da 0,1 a 5000 grammi"

    /** Numero positivo (virgola o punto), altrimenti null. */
    fun parse(text: String): Double? = text.trim().replace(',', '.').toDoubleOrNull()?.takeIf { it > 0.0 }

    /** Grammi di una voce di diario: validi solo tra il minimo e il massimo del server. */
    fun parseDiary(text: String): Double? =
        parse(text)?.takeIf { it >= Config.DIARY_GRAMS_MIN && it <= Config.DIARY_GRAMS_MAX }

    /** Messaggio da mostrare nell'editor del diario: null se il campo è vuoto o valido. */
    fun diaryError(text: String): String? =
        if (text.isBlank() || parseDiary(text) != null) null else MSG_DIARY_RANGE
}
