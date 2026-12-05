package it.davraf.nutrizionino

/** Costanti centralizzate dell'app: nessun valore "magico" sparso nel codice. */
object Config {
    const val DB_NAME = "nutrizionino.db"
    const val SECURE_PREFS_NAME = "nutrizionino_secure_prefs"

    // Esempio mostrato nel campo vuoto; l'indirizzo vero preimpostato è BuildConfig.DEFAULT_SERVER_URL (gradle.properties)
    const val ADDRESS_HINT = "http://192.168.1.10:5076"

    const val CONNECT_TIMEOUT_SECONDS = 5L
    const val CALL_TIMEOUT_SECONDS = 60L

    /** Intervallo della sincronizzazione periodica (minimo consentito da WorkManager). */
    const val PERIODIC_INTERVAL_MINUTES = 30L
    const val BACKOFF_DELAY_SECONDS = 60L

    const val WORK_SYNC_NOW = "nutrizionino-sync-now"
    const val WORK_SYNC_PERIODIC = "nutrizionino-sync-periodic"

    /** Massimo di elementi per batch di push (limite del server: SyncLimits.MaxPushBatch). */
    const val MAX_PUSH_BATCH = 200

    const val RECIPE_NAME_MAX_LENGTH = 50
    const val DIARY_FOOD_NAME_MAX_LENGTH = 100

    /** Limiti allineati alla validazione del server. */
    const val RECIPE_MAX_WEIGHT_GRAMS = 9999.99
    const val RECIPE_MAX_INGREDIENTS = 100
    const val DIARY_GRAMS_MIN = 0.1
    const val DIARY_GRAMS_MAX = 5000.0

    const val RECENT_FOODS_COUNT = 15
    const val SEARCH_RESULTS_LIMIT = 100

    /** Energia: nutriente del catalogo da cui si ricavano le kcal. */
    const val ENERGY_NUTRIENT_NAME = "Energia"
    const val KJ_PER_KCAL = 4.184
}

/** Percorsi e header del contratto di sincronizzazione (api/v1/sync). */
object ApiContract {
    const val HEADER_DEVICE_KEY = "X-Device-Key"
    const val PATH_BASE = "api/v1/sync"
    const val PATH_LOOKUPS = "lookups"
    const val PATH_FOODS = "foods"
    const val PATH_RECIPES = "recipes"
    const val PATH_DIARY = "diary"
    const val QUERY_SINCE = "since"
    const val QUERY_CURSOR = "cursor"
}

/** Esiti di un elemento inviato (SyncItemStatus del server). */
object PushStatus {
    const val CREATED = "created"
    const val UPDATED = "updated"
    const val DELETED = "deleted"
    const val UNCHANGED = "unchanged"
    const val REJECTED = "rejected"
}

/** Chiavi della tabella sync_state. */
object SyncKeys {
    const val FOODS_SINCE = "foods.since"
    const val RECIPES_SINCE = "recipes.since"
    const val DIARY_SINCE = "diary.since"
    const val LAST_ATTEMPT = "last.attempt"
    const val LAST_SUCCESS = "last.success"
    const val LAST_STATUS = "last.status"

    const val STATUS_OK = "ok"
    const val STATUS_UNAUTHORIZED = "unauthorized"
    const val STATUS_UNREACHABLE = "unreachable"
    const val STATUS_ERROR = "error"
}
