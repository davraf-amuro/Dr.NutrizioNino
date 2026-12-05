package it.davraf.nutrizionino

import it.davraf.nutrizionino.domain.SectionPicker
import it.davraf.nutrizionino.domain.SectionRef
import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Test
import java.time.LocalTime

class SectionPickerTest {
    private fun s(order: Int, name: String, start: String?) =
        SectionRef("id$order", name, order, start?.let(LocalTime::parse))

    private val sections = listOf(
        s(1, "Colazione", "05:00"),
        s(2, "Spuntino", "10:00"),
        s(3, "Pranzo", "12:00"),
        s(4, "Merenda", "16:00"),
        s(5, "Cena", "19:00"),
        s(6, "Pasto notturno", "22:30"),
    )

    private fun at(h: Int, m: Int = 0, list: List<SectionRef> = sections) =
        SectionPicker.pick(list, LocalTime.of(h, m))?.name

    @Test fun prima_della_prima_sezione_giro_di_mezzanotte() = assertEquals("Pasto notturno", at(4))
    @Test fun inizio_colazione() = assertEquals("Colazione", at(5))
    @Test fun spuntino() = assertEquals("Spuntino", at(10, 45))
    @Test fun inizio_pranzo() = assertEquals("Pranzo", at(12))
    @Test fun ultimo_minuto_di_pranzo() = assertEquals("Pranzo", at(15, 59))
    @Test fun inizio_merenda() = assertEquals("Merenda", at(16))
    @Test fun merenda_fino_a_cena() = assertEquals("Merenda", at(18, 15))
    @Test fun inizio_cena() = assertEquals("Cena", at(19))
    @Test fun inizio_pasto_notturno() = assertEquals("Pasto notturno", at(22, 30))
    @Test fun notte_fonda() = assertEquals("Pasto notturno", at(2))

    @Test
    fun l_ordine_della_lista_non_conta() {
        assertEquals("Pranzo", at(13, 0, sections.reversed()))
        assertEquals("Pasto notturno", at(4, 0, sections.reversed()))
    }

    @Test
    fun senza_orari_prende_la_prima_per_displayOrder() {
        val odd = listOf(s(2, "Secondo", null), s(1, "Primo", null))
        assertEquals("Primo", at(13, 0, odd))
    }

    @Test fun lista_vuota_da_null() = assertNull(SectionPicker.pick(emptyList(), LocalTime.NOON))

    @Test
    fun sezioni_senza_orario_sono_ignorate_se_ce_n_e_con_orario() {
        val mixed = listOf(s(1, "Libera", null), s(2, "Pranzo", "12:00"), s(3, "Cena", "19:00"))
        assertEquals("Pranzo", at(14, 0, mixed))
        assertEquals("Cena", at(3, 0, mixed)) // giro di mezzanotte fra quelle con orario
    }

    @Test
    fun a_parita_di_orario_vince_il_displayOrder_piu_basso() {
        val tie = listOf(s(2, "B", "12:00"), s(1, "A", "12:00"))
        assertEquals("A", at(13, 0, tie))
        assertEquals("A", at(1, 0, tie))
    }

    @Test
    fun parsing_tollerante_dell_orario() {
        assertEquals(12 * 3600, SectionPicker.parseStartSeconds("12:00:00"))
        assertEquals(22 * 3600 + 30 * 60, SectionPicker.parseStartSeconds("22:30"))
        assertNull(SectionPicker.parseStartSeconds(null))
        assertNull(SectionPicker.parseStartSeconds(""))
        assertNull(SectionPicker.parseStartSeconds("xx"))
    }
}
