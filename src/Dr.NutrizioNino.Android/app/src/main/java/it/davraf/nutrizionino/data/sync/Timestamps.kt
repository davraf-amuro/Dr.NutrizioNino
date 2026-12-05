package it.davraf.nutrizionino.data.sync

import java.time.Instant
import java.time.LocalDateTime
import java.time.OffsetDateTime
import java.time.ZoneOffset
import java.time.format.DateTimeFormatter

/** Conversioni di date del contratto (ISO 8601). */
object Timestamps {

    /** DateTime UTC del server: con o senza 'Z' finale. */
    fun parseUtcMillis(text: String): Long = try {
        Instant.parse(text).toEpochMilli()
    } catch (_: Exception) {
        LocalDateTime.parse(text).toInstant(ZoneOffset.UTC).toEpochMilli()
    }

    /** DateTimeOffset del server: ritorna istante e offset. */
    fun parseOffset(text: String): Pair<Long, Int> {
        val odt = OffsetDateTime.parse(text)
        return odt.toInstant().toEpochMilli() to odt.offset.totalSeconds
    }

    fun formatOffset(millis: Long, offsetSeconds: Int): String =
        OffsetDateTime.ofInstant(Instant.ofEpochMilli(millis), ZoneOffset.ofTotalSeconds(offsetSeconds))
            .format(DateTimeFormatter.ISO_OFFSET_DATE_TIME)

    fun formatUtc(millis: Long): String = Instant.ofEpochMilli(millis).toString()
}
