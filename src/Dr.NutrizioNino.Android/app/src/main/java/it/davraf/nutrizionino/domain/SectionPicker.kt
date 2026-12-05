package it.davraf.nutrizionino.domain

import java.time.LocalTime

/** Sezione di pasto con ordine di visualizzazione e orario di inizio (null = senza orario). */
data class SectionRef(
    val id: String,
    val name: String,
    val displayOrder: Int = 0,
    val startTime: LocalTime? = null,
)

/**
 * Sceglie la sezione del diario in base all'orario di inizio di ogni sezione, con la stessa regola del
 * server (SectionClock):
 * - si considerano solo le sezioni con orario;
 * - vince quella con l'orario più alto <= ora del pasto;
 * - se non ce n'è (ora prima della prima sezione) vince quella con l'orario più alto (giro di mezzanotte);
 * - nessuna sezione con orario: la prima per ordine di visualizzazione (solo una proposta);
 * - nessuna sezione: null.
 * A parità di orario (il server lo vieta) vince l'ordine di visualizzazione più basso.
 */
object SectionPicker {

    fun pick(sections: List<SectionRef>, time: LocalTime): SectionRef? {
        val timed = sections.filter { it.startTime != null }
        if (timed.isEmpty()) return sections.minByOrNull { it.displayOrder }
        // Ordinate per orario crescente e, a parità, per displayOrder decrescente: last() prende il displayOrder più basso.
        val ordered = timed.sortedWith(compareBy<SectionRef> { it.startTime }.thenByDescending { it.displayOrder })
        return ordered.lastOrNull { !it.startTime!!.isAfter(time) } ?: ordered.last()
    }

    /** "HH:mm:ss" o "HH:mm" -> secondi dalla mezzanotte; null se assente o non valido. */
    fun parseStartSeconds(text: String?): Int? {
        if (text.isNullOrBlank()) return null
        return try {
            LocalTime.parse(text.trim()).toSecondOfDay()
        } catch (_: java.time.format.DateTimeParseException) {
            null
        }
    }
}
