package it.davraf.nutrizionino.data.sync

import it.davraf.nutrizionino.PushStatus
import it.davraf.nutrizionino.data.db.DiaryEntryEntity

/** Cosa fare di un elemento inviato in base all'esito del server. */
data class PushDisposition(
    /** Togliere l'elemento dall'outbox. */
    val clearPending: Boolean,
    /** Errore da mostrare sull'elemento locale (solo rifiuto). */
    val error: String?,
    /** Il server ha una versione diversa/più recente: rifare il pull completo. */
    val needsRefetch: Boolean,
)

object PushOutcomeMapper {
    private const val GENERIC_REJECTION = "Il PC non ha accettato questa voce"

    /** created/updated/deleted/unchanged → via dall'outbox; rejected → via dall'outbox ma con errore; sconosciuto → resta. */
    fun map(status: String?, error: String?): PushDisposition = when (status) {
        PushStatus.CREATED, PushStatus.UPDATED, PushStatus.DELETED ->
            PushDisposition(clearPending = true, error = null, needsRefetch = false)
        PushStatus.UNCHANGED -> PushDisposition(clearPending = true, error = null, needsRefetch = true)
        PushStatus.REJECTED ->
            PushDisposition(clearPending = true, error = error?.takeIf { it.isNotBlank() } ?: GENERIC_REJECTION, needsRefetch = false)
        else -> PushDisposition(clearPending = false, error = null, needsRefetch = false)
    }
}

enum class MergeAction { Skip, Delete, Upsert }

/** Regole del pull: le modifiche locali ancora in outbox non si sovrascrivono mai. */
object PullRules {
    fun diary(local: DiaryEntryEntity?, remoteIsDeleted: Boolean): MergeAction = when {
        local != null && local.pending -> MergeAction.Skip
        remoteIsDeleted -> MergeAction.Delete
        else -> MergeAction.Upsert
    }

    fun recipe(localPending: Boolean?, remoteIsDeleted: Boolean): MergeAction = when {
        localPending == true -> MergeAction.Skip
        remoteIsDeleted -> MergeAction.Delete
        else -> MergeAction.Upsert
    }
}
