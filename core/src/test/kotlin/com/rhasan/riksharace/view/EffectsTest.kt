package com.rhasan.riksharace.view

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import kotlin.random.Random

class EffectsTest {
    @Test
    fun `shake trauma is capped and decays to rest`() {
        val shake = ScreenShake()
        shake.add(0.7f)
        shake.add(0.7f)
        assertEquals(1f, shake.trauma)
        shake.update(0.1f)
        assertTrue(shake.trauma < 1f)
        repeat(100) { shake.update(0.1f) }
        assertEquals(0f, shake.trauma)
        assertEquals(0f, shake.offsetX)
        assertEquals(0f, shake.offsetY)
    }

    @Test
    fun `shake offset stays within bounds`() {
        val shake = ScreenShake(maxOffset = 10f)
        shake.add(1f)
        repeat(30) {
            shake.update(0.01f)
            assertTrue(kotlin.math.abs(shake.offsetX) <= 10f)
            assertTrue(kotlin.math.abs(shake.offsetY) <= 10f)
        }
    }

    @Test
    fun `sparks fly, fall and expire`() {
        val particles = Particles(Random(1))
        particles.sparks(100f, 100f, count = 10)
        assertEquals(10, particles.items.size)
        particles.update(0.05f)
        assertTrue(particles.items.all { it.alpha < 1f })
        repeat(20) { particles.update(0.1f) }
        assertTrue(particles.items.isEmpty())
    }

    @Test
    fun `smoke drifts back and up`() {
        val particles = Particles(Random(2))
        particles.smoke(100f, 100f)
        particles.update(0.1f)
        val puff = particles.items.single()
        assertTrue(puff.x < 100f)
        assertTrue(puff.y > 100f)
    }
}
