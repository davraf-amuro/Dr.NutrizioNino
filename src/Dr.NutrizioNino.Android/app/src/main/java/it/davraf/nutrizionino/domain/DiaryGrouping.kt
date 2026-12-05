package it.davraf.nutrizionino.domain

/** Voce di diario pronta per la visualizzazione. */
data class DiaryItem(
    val id: String,
    val sectionId: String?,
    val eatenAtMillis: Long,
    val foodName: String,
    val grams: Double,
    val kcal: Double?,
    val isProvisional: Boolean,
    val pending: Boolean,
    val lastError: String?,
)

data class DiaryGroup(val sectionId: String?, val sectionName: String, val items: List<DiaryItem>, val kcal: Double)

object DiaryGrouping {
    const val NO_SECTION_NAME = "Senza sezione"

    /**
     * Raggruppa le voci per sezione nell'ordine delle sezioni del server; le voci con sezione
     * sconosciuta o assente vanno in coda in "Senza sezione". Le sezioni vuote non compaiono.
     */
    fun group(items: List<DiaryItem>, sections: List<SectionRef>): List<DiaryGroup> {
        val known = sections.map { it.id }.toSet()
        val groups = sections.mapNotNull { section ->
            val inSection = items.filter { it.sectionId == section.id }.sortedBy { it.eatenAtMillis }
            if (inSection.isEmpty()) null else DiaryGroup(section.id, section.name, inSection, totalKcal(inSection))
        }
        val orphans = items.filter { it.sectionId == null || it.sectionId !in known }.sortedBy { it.eatenAtMillis }
        return if (orphans.isEmpty()) groups else groups + DiaryGroup(null, NO_SECTION_NAME, orphans, totalKcal(orphans))
    }

    /** Totale kcal: le voci senza kcal (provvisorie) non contano. */
    fun totalKcal(items: List<DiaryItem>): Double = items.sumOf { it.kcal ?: 0.0 }
}
