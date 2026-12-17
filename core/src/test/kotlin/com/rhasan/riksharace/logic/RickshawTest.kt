package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.assertThrows

class RickshawTest {
    private val rickshaw = Rickshaw(laneCount = 3)

    @Test
    fun `starts in the middle lane, on the ground, undamaged`() {
        assertEquals(1, rickshaw.lane)
        assertEquals(1, rickshaw.occupiedLane)
        assertFalse(rickshaw.isAirborne)
        assertEquals(0f, rickshaw.damage)
        assertFalse(rickshaw.isWrecked)
    }

    @Test
    fun `steering changes lane until the edge of the road`() {
        assertTrue(rickshaw.steer(1))
        assertEquals(2, rickshaw.lane)
        assertFalse(rickshaw.steer(1))
        assertEquals(2, rickshaw.lane)
        assertTrue(rickshaw.steer(-1))
        assertTrue(rickshaw.steer(-1))
        assertFalse(rickshaw.steer(-1))
        assertEquals(0, rickshaw.lane)
    }

    @Test
    fun `steering rejects invalid directions`() {
        assertThrows<IllegalArgumentException> { rickshaw.steer(2) }
    }

    @Test
    fun `moves smoothly to the target lane`() {
        rickshaw.steer(1)
        rickshaw.update(0.05f)
        assertEquals(1.3f, rickshaw.lanePosition, 1e-4f)
        assertEquals(1, rickshaw.occupiedLane)
        rickshaw.update(0.05f)
        assertEquals(2, rickshaw.occupiedLane)
        rickshaw.update(1f)
        assertEquals(2f, rickshaw.lanePosition)
    }

    @Test
    fun `jump follows an arc and lands`() {
        assertTrue(rickshaw.jump())
        assertTrue(rickshaw.isAirborne)
        assertFalse(rickshaw.jump(), "cannot jump twice")
        rickshaw.update(Tuning.JUMP_DURATION / 2)
        assertEquals(Tuning.JUMP_HEIGHT, rickshaw.height, 1e-4f)
        rickshaw.update(Tuning.JUMP_DURATION / 2 + 0.01f)
        assertFalse(rickshaw.isAirborne)
        assertEquals(0f, rickshaw.height)
        assertTrue(rickshaw.jump(), "can jump again after landing")
    }

    @Test
    fun `damage is followed by a short invulnerability window`() {
        assertTrue(rickshaw.takeDamage(30f))
        assertEquals(30f, rickshaw.damage)
        assertFalse(rickshaw.takeDamage(30f))
        assertEquals(30f, rickshaw.damage)
        rickshaw.update(Tuning.INVULNERABLE_AFTER_HIT)
        assertTrue(rickshaw.takeDamage(30f))
        assertEquals(60f, rickshaw.damage)
    }

    @Test
    fun `damage is capped and wrecks the rickshaw`() {
        rickshaw.takeDamage(250f)
        assertEquals(Tuning.MAX_DAMAGE, rickshaw.damage)
        assertEquals(1f, rickshaw.damageFraction)
        assertTrue(rickshaw.isWrecked)
        rickshaw.update(5f)
        assertFalse(rickshaw.takeDamage(1f), "a wrecked rickshaw takes no more damage")
    }

    @Test
    fun `repair reduces damage but not below zero`() {
        rickshaw.takeDamage(30f)
        rickshaw.repair(20f)
        assertEquals(10f, rickshaw.damage)
        rickshaw.repair(50f)
        assertEquals(0f, rickshaw.damage)
    }
}
