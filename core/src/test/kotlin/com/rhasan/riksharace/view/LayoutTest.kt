package com.rhasan.riksharace.view

import com.rhasan.riksharace.logic.ObstacleKind
import com.rhasan.riksharace.logic.Tuning
import org.junit.jupiter.api.Assertions.assertEquals
import org.junit.jupiter.api.Assertions.assertTrue
import org.junit.jupiter.api.Test

class LayoutTest {
    @Test
    fun `lanes stack upwards inside the road`() {
        val lanes = (0 until Tuning.LANE_COUNT).map { Layout.laneBaseY(it.toFloat()) }
        assertTrue(lanes.zipWithNext().all { (a, b) -> b - a == Layout.LANE_HEIGHT })
        assertTrue(lanes.first() > Layout.ROAD_BOTTOM)
        // Wheels sit a little above the bottom of their lane.
        assertTrue(lanes.last() + Layout.LANE_HEIGHT - 6f <= Layout.ROAD_TOP)
    }

    @Test
    fun `lane position between lanes is interpolated`() {
        assertEquals(
            (Layout.laneBaseY(0f) + Layout.laneBaseY(1f)) / 2,
            Layout.laneBaseY(0.5f),
        )
    }

    @Test
    fun `obstacles spawn off the right edge of the narrowest screen`() {
        assertTrue(Layout.screenXForRear(Tuning.SPAWN_AHEAD) > Layout.MIN_WIDTH * 1.4f)
    }

    @Test
    fun `tile offset wraps and scales with parallax`() {
        assertEquals(0f, Layout.tileOffset(0f, 1f, 64f))
        assertEquals(24f, Layout.tileOffset(1f, 1f, 64f))
        assertEquals(12f, Layout.tileOffset(1f, 0.5f, 64f))
        val wrapped = Layout.tileOffset(100f, 1f, 64f)
        assertTrue(wrapped >= 0f && wrapped < 64f)
        assertEquals((100f * 24f) % 64f, wrapped, 1e-3f)
    }

    @Test
    fun `sprite lengths roughly match collision lengths`() {
        val artWidths = mapOf(
            ObstacleKind.BUS to 84, ObstacleKind.CNG to 32, ObstacleKind.COW to 28,
            ObstacleKind.POTHOLE to 18, ObstacleKind.PUDDLE to 24, ObstacleKind.REPAIR_KIT to 13,
        )
        for ((kind, px) in artWidths) {
            val drawnMetres = px * Layout.SPRITE_SCALE / Layout.PIXELS_PER_METRE
            assertEquals(kind.length, drawnMetres, kind.length * 0.25f, kind.name)
        }
    }

    @Test
    fun `every obstacle kind has a sprite and only ground hazards are flat`() {
        assertEquals(ObstacleKind.entries.size, ObstacleKind.entries.map(Layout::spriteName).toSet().size)
        assertEquals(setOf(ObstacleKind.POTHOLE, ObstacleKind.PUDDLE), ObstacleKind.entries.filter(Layout::isFlat).toSet())
    }
}
