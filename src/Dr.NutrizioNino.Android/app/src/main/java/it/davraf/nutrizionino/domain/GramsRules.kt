package it.davraf.nutrizionino.domain

import it.davraf.nutrizionino.Config
import java.text.NumberFormat
import java.util.Locale

/** Lettura e limiti dei grammi digitati. */
object GramsRules {
    private const val MAX_LIMIT_DECIMALS = 2

    /** Valore di un limite in formato italiano (virgola decimale, senza migliaia, senza zeri inutili). */
    fun formatLimit(value: Double): String = NumberFormat.getNumberInstance(Locale.ITALY).apply {
        isGroupingUsed = false
        maximumFractionDigits = MAX_LIMIT_DECIMALS
    }.format(value)

    /** Messaggio sull'intervallo dei grammi del diario, derivato dai limiti di Config. */
    val MSG_DIARY_RANGE: String
        get() = "Inserisci da ${formatLimit(Config.DIARY_GRAMS_MIN)} a ${formatLimit(Config.DIARY_GRAMS_MAX)} grammi"

    /** Numero positivo (virgola o punto), altrimenti null. */
    fun parse(text: String): Double? = text.trim().replace(',', '.').toDoubleOrNull()?.takeIf { it > 0.0 }

    /** Grammi di una voce di diario: validi solo tra il minimo e il massimo del server. */
    fun parseDiary(text: String): Double? =
        parse(text)?.takeIf { it >= Config.DIARY_GRAMS_MIN && it <= Config.DIARY_GRAMS_MAX }

    /** Messaggio da mostrare nell'editor del diario: null se il campo è vuoto o valido. */
    fun diaryError(text: String): String? =
        if (text.isBlank() || parseDiary(text) != null) null else MSG_DIARY_RANGE
}
