package it.davraf.nutrizionino.data

/** Esito del salvataggio di una ricetta sul telefono. */
sealed interface SaveRecipeResult {
    data class Saved(val id: String) : SaveRecipeResult
    /** Esiste già una ricetta locale con lo stesso nome (senza maiuscole). */
    data object NameTaken : SaveRecipeResult
    /** La ricetta da correggere non c'è più o non è una ricetta locale rifiutata. */
    data object NotEditable : SaveRecipeResult
    /** Ricetta fuori dai limiti (peso totale o numero di ingredienti). */
    data class OutOfLimits(val message: String) : SaveRecipeResult
}
