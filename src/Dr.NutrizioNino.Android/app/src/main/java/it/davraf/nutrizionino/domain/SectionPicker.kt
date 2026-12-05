package it.davraf.nutrizionino.domain

import java.time.LocalTime

/** Sezione di pasto, nell'ordine dato dal server. */
data class SectionRef(val id: String, val name: String)

/**
 * Sceglie la sezione del diario più adatta all'ora. Il server fornisce solo i nomi delle sezioni:
 * si cercano per parola chiave (colazione, pranzo, ...) in base alla fascia oraria. Se nessun nome
 * corrisponde si ripiega sulla prima sezione.
 */
object SectionPicker {

    private val breakfast = listOf("colazione")
    private val morningSnack = listOf("spuntino", "snack", "merenda")
    private val lunch = listOf("pranzo")
    private val afternoonSnack = listOf("merenda", "spuntino", "snack")
    private val dinner = listOf("cena")
    private val night = listOf("spuntino", "snack", "cena")

    /** Parole chiave, in ordine di priorità, per la fascia oraria di [time]. */
    fun keywordsFor(time: LocalTime): List<String> {
        val minutes = time.hour * 60 + time.minute
        return when {
            minutes in (4 * 60) until (10 * 60 + 30) -> breakfast
            minutes in (10 * 60 + 30) until (11 * 60 + 30) -> morningSnack
            minutes in (11 * 60 + 30) until (15 * 60) -> lunch
            minutes in (15 * 60) until (18 * 60 + 30) -> afternoonSnack
            minutes in (18 * 60 + 30) until (22 * 60 + 30) -> dinner
            else -> night
        }
    }

    fun pick(sections: List<SectionRef>, time: LocalTime): SectionRef? {
        for (keyword in keywordsFor(time)) {
            sections.firstOrNull { it.name.contains(keyword, ignoreCase = true) }?.let { return it }
        }
        return sections.firstOrNull()
    }
}
