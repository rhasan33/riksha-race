package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertFalse
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test

class ObstacleTest {
    @Test
    fun `parked obstacles approach at the player's speed`() {
        val pothole = Obstacle(ObstacleKind.POTHOLE, lane = 1, x = 20f)
        pothole.advance(playerSpeed = 10f, dt = 0.5f)
        assertEquals(15f, pothole.x)
    }

    @Test
    fun `slower traffic is overtaken at the speed difference`() {
        val bus = Obstacle(ObstacleKind.BUS, lane = 1, x = 20f)
        bus.advance(playerSpeed = 10f, dt = 1f)
        assertEquals(16f, bus.x)
    }

    @Test
    fun `overlap uses the rickshaw length and obstacle length`() {
        val half = Tuning.RICKSHAW_LENGTH / 2
        val pothole = Obstacle(ObstacleKind.POTHOLE, lane = 1, x = half + 0.01f)
        assertFalse(pothole.overlapsRickshaw())
        pothole.x = half - 0.01f
        assertTrue(pothole.overlapsRickshaw())
        pothole.x = -half - ObstacleKind.POTHOLE.length + 0.01f
        assertTrue(pothole.overlapsRickshaw())
        pothole.x = -half - ObstacleKind.POTHOLE.length - 0.01f
        assertFalse(pothole.overlapsRickshaw())
    }

    @Test
    fun `collides only in the occupied lane`() {
        val rickshaw = Rickshaw()
        assertTrue(Obstacle(ObstacleKind.CNG, lane = 1, x = 0f).collidesWith(rickshaw))
        assertFalse(Obstacle(ObstacleKind.CNG, lane = 0, x = 0f).collidesWith(rickshaw))
    }

    @Test
    fun `jumping clears low obstacles but not vehicles`() {
        val rickshaw = Rickshaw()
        rickshaw.jump()
        rickshaw.update(0.1f)
        assertFalse(Obstacle(ObstacleKind.POTHOLE, lane = 1, x = 0f).collidesWith(rickshaw))
        assertFalse(Obstacle(ObstacleKind.COW, lane = 1, x = 0f).collidesWith(rickshaw))
        assertTrue(Obstacle(ObstacleKind.BUS, lane = 1, x = 0f).collidesWith(rickshaw))
    }

    @Test
    fun `consumed obstacles never collide`() {
        val obstacle = Obstacle(ObstacleKind.BUS, lane = 1, x = 0f).apply { consumed = true }
        assertFalse(obstacle.collidesWith(Rickshaw()))
    }

    @Test
    fun `hazards exclude pickups`() {
        assertFalse(ObstacleKind.REPAIR_KIT in ObstacleKind.hazards)
        assertTrue(ObstacleKind.hazards.all { it.damage > 0f })
        assertTrue(ObstacleKind.BUS.isVehicle)
        assertFalse(ObstacleKind.POTHOLE.isVehicle)
    }
}
