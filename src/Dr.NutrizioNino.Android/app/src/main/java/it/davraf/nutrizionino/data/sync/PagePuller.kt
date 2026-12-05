package it.davraf.nutrizionino.data.sync

import it.davraf.nutrizionino.data.remote.PageDto

/** Scorre le pagine di un pull seguendo il cursore opaco del server. */
object PagePuller {
    /**
     * La prima pagina si chiede senza cursore; si continua finché `hasMore` e `nextCursor` sono presenti.
     * Il `serverTime` della prima pagina viene passato a [saveSince] solo a giro finito: se una pagina
     * fallisce (eccezione) il `since` non avanza. Ritorna il numero di pagine lette.
     */
    suspend fun <T> pull(
        since: String?,
        fetch: suspend (since: String?, cursor: String?) -> PageDto<T>,
        apply: suspend (List<T>) -> Unit,
        saveSince: suspend (String) -> Unit,
    ): Int {
        var cursor: String? = null
        var nextSince: String? = null
        var pages = 0
        while (true) {
            val page = fetch(since, cursor)
            if (pages == 0) nextSince = page.serverTime
            pages++
            apply(page.items)
            if (!page.hasMore) break
            val next = page.nextCursor
            // hasMore senza cursore o cursore ripetuto: risposta incoerente, il giro fallisce senza avanzare since.
            check(next != null && next != cursor) { "Cursore di paginazione mancante o ripetuto" }
            cursor = next
        }
        nextSince?.let { saveSince(it) }
        return pages
    }
}
