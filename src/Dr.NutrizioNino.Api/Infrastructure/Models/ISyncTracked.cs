namespace Dr.NutrizioNino.Api.Models;

/// <summary>
/// Entità sincronizzata con l'app Android: <see cref="UpdatedAt"/> è aggiornato da
/// <c>SyncTimestampInterceptor</c> a ogni salvataggio (anche quando cambia una riga figlia) e
/// <see cref="IsDeleted"/> sostituisce la cancellazione fisica, così il telefono riceve le cancellazioni.
/// </summary>
public interface ISyncTracked
{
    /// <summary>Ultima modifica in UTC: il pull incrementale restituisce le righe con UpdatedAt &gt; since.</summary>
    DateTime UpdatedAt { get; set; }

    /// <summary>Cancellazione logica: nascosta dal filtro globale, visibile al pull come tombstone.</summary>
    bool IsDeleted { get; set; }
}
