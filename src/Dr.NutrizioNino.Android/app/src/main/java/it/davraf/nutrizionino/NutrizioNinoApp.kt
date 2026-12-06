package it.davraf.nutrizionino

import android.app.Application
import android.content.Context
import androidx.room.Room
import it.davraf.nutrizionino.data.AppRepository
import it.davraf.nutrizionino.data.SettingsStore
import it.davraf.nutrizionino.data.db.AppDatabase
import it.davraf.nutrizionino.data.db.MIGRATION_1_2
import it.davraf.nutrizionino.data.remote.HttpSyncApi
import it.davraf.nutrizionino.data.sync.SyncEngine
import it.davraf.nutrizionino.work.SyncScheduler

/** Container manuale delle dipendenze (nessun framework di DI). */
class AppContainer(context: Context) {
    private val appContext = context.applicationContext

    val database: AppDatabase by lazy {
        Room.databaseBuilder(appContext, AppDatabase::class.java, Config.DB_NAME)
            .addMigrations(MIGRATION_1_2)
            .build()
    }
    val settings: SettingsStore by lazy { SettingsStore(appContext) }
    val api: HttpSyncApi by lazy { HttpSyncApi({ settings.connection() }) }
    val syncEngine: SyncEngine by lazy { SyncEngine(database, api) }
    val repository: AppRepository by lazy {
        AppRepository(
            database,
            onChanged = { SyncScheduler.enqueueNow(appContext) },
            runExclusive = { block -> syncEngine.exclusive(block) },
        )
    }
}

class NutrizioNinoApp : Application() {
    lateinit var container: AppContainer
        private set

    override fun onCreate() {
        super.onCreate()
        container = AppContainer(this)
        SyncScheduler.schedulePeriodic(this)
    }
}
