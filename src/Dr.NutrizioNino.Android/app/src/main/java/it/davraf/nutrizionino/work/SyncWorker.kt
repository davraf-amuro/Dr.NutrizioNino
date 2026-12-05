package it.davraf.nutrizionino.work

import android.content.Context
import androidx.work.BackoffPolicy
import androidx.work.Constraints
import androidx.work.CoroutineWorker
import androidx.work.Data
import androidx.work.ExistingPeriodicWorkPolicy
import androidx.work.ExistingWorkPolicy
import androidx.work.NetworkType
import androidx.work.OneTimeWorkRequestBuilder
import androidx.work.PeriodicWorkRequestBuilder
import androidx.work.WorkManager
import androidx.work.WorkerParameters
import it.davraf.nutrizionino.Config
import it.davraf.nutrizionino.NutrizioNinoApp
import it.davraf.nutrizionino.data.sync.SyncStatus
import java.util.concurrent.TimeUnit

/**
 * Esegue un giro di sincronizzazione. PC spento = nessun errore: il lavoro termina con successo
 * (la prossima occasione è quella periodica); solo il lavoro "dopo una modifica" riprova con backoff.
 * Con token non valido (401) non si riprova.
 */
class SyncWorker(context: Context, params: WorkerParameters) : CoroutineWorker(context, params) {
    override suspend fun doWork(): Result {
        val container = (applicationContext as NutrizioNinoApp).container
        if (container.settings.connection() == null) return Result.success()
        val report = container.syncEngine.run()
        val oneShot = inputData.getBoolean(KEY_ONE_SHOT, false)
        return when (report.status) {
            SyncStatus.Ok, SyncStatus.Unauthorized -> Result.success()
            SyncStatus.Unreachable, SyncStatus.Error -> if (oneShot) Result.retry() else Result.success()
        }
    }

    companion object {
        const val KEY_ONE_SHOT = "oneShot"
    }
}

/** Pianificazione: uno immediato dopo ogni modifica e uno periodico, solo su rete non a consumo (Wi-Fi). */
object SyncScheduler {
    private val constraints = Constraints.Builder()
        .setRequiredNetworkType(NetworkType.UNMETERED)
        .build()

    fun enqueueNow(context: Context) {
        val request = OneTimeWorkRequestBuilder<SyncWorker>()
            .setConstraints(constraints)
            .setInputData(Data.Builder().putBoolean(SyncWorker.KEY_ONE_SHOT, true).build())
            .setBackoffCriteria(BackoffPolicy.EXPONENTIAL, Config.BACKOFF_DELAY_SECONDS, TimeUnit.SECONDS)
            .build()
        WorkManager.getInstance(context)
            .enqueueUniqueWork(Config.WORK_SYNC_NOW, ExistingWorkPolicy.APPEND_OR_REPLACE, request)
    }

    fun schedulePeriodic(context: Context) {
        val request = PeriodicWorkRequestBuilder<SyncWorker>(Config.PERIODIC_INTERVAL_MINUTES, TimeUnit.MINUTES)
            .setConstraints(constraints)
            .setBackoffCriteria(BackoffPolicy.EXPONENTIAL, Config.BACKOFF_DELAY_SECONDS, TimeUnit.SECONDS)
            .build()
        WorkManager.getInstance(context)
            .enqueueUniquePeriodicWork(Config.WORK_SYNC_PERIODIC, ExistingPeriodicWorkPolicy.KEEP, request)
    }
}
