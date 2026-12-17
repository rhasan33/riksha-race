package com.rhasan.riksharace.logic

import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertNull
import org.junit.jupiter.api.Test

class SwipeDetectorTest {
    private val detector = SwipeDetector()
    private val height = 1000f

    private fun gesture(dx: Float, dy: Float, millis: Long = 150): PlayerAction? {
        detector.touchDown(500f, 500f, 0)
        return detector.touchUp(500f + dx, 500f + dy, millis, height)
    }

    @Test
    fun `swipe up steers up`() = assertEquals(PlayerAction.STEER_UP, gesture(dx = 10f, dy = -120f))

    @Test
    fun `swipe down steers down`() = assertEquals(PlayerAction.STEER_DOWN, gesture(dx = -10f, dy = 90f))

    @Test
    fun `tap jumps`() = assertEquals(PlayerAction.JUMP, gesture(dx = 5f, dy = 5f))

    @Test
    fun `mostly horizontal drag does nothing`() = assertNull(gesture(dx = 300f, dy = 80f))

    @Test
    fun `slow press does nothing`() = assertNull(gesture(dx = 0f, dy = -200f, millis = 2000))

    @Test
    fun `release without press does nothing`() = assertNull(detector.touchUp(1f, 1f, 10, height))

    @Test
    fun `a gesture is only reported once`() {
        assertEquals(PlayerAction.JUMP, gesture(0f, 0f))
        assertNull(detector.touchUp(500f, 500f, 200, height))
    }
}
