package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test

class HighScoreTest {
    private class MemoryStore(var value: Int = 0, var saves: Int = 0) : ScoreStore {
        override fun load() = value
        override fun save(score: Int) {
            value = score
            saves++
        }
    }

    @Test
    fun `loads the stored best`() {
        assertEquals(250, HighScore(MemoryStore(250)).best)
    }

    @Test
    fun `saves only new records`() {
        val store = MemoryStore(100)
        val highScore = HighScore(store)
        assertFalse(highScore.submit(80))
        assertFalse(highScore.submit(100))
        assertEquals(0, store.saves)
        assertTrue(highScore.submit(130))
        assertEquals(130, highScore.best)
        assertEquals(130, store.value)
        assertEquals(1, store.saves)
    }
}
