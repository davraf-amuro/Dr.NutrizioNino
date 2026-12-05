package it.davraf.nutrizionino

import it.davraf.nutrizionino.data.remote.BaseUrl
import org.junit.Assert.assertEquals
import org.junit.Test

/** Indirizzo del PC: senza valore salvato vale quello preimpostato nella build. */
class BaseUrlDefaultTest {
    private val default = "http://192.168.178.42:5076"

    @Test
    fun noSavedAddress_usesDefault() {
        assertEquals(default, BaseUrl.orDefault(null, default))
        assertEquals(default, BaseUrl.orDefault("", default))
        assertEquals(default, BaseUrl.orDefault("   ", default))
    }

    @Test
    fun savedAddress_winsOverDefault() {
        assertEquals("http://10.0.0.5:5076", BaseUrl.orDefault("10.0.0.5:5076/", default))
    }

    @Test
    fun defaultIsNormalized() {
        assertEquals(default, BaseUrl.orDefault(null, " 192.168.178.42:5076/ "))
    }

    @Test
    fun buildConfig_hasDefaultAddress() {
        assertEquals(default, BuildConfig.DEFAULT_SERVER_URL)
    }
}
