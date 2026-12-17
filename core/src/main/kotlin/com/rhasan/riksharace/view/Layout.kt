package com.rhasan.riksharace.view

import com.rhasan.riksharace.logic.ObstacleKind
import kotlin.math.floor

/**
 * Maps the simulation onto the screen. The virtual screen is [HEIGHT] units
 * tall and at least [MIN_WIDTH] wide; the road runs left to right with lane 0
 * nearest the viewer (bottom of the screen).
 */
object Layout {
    const val MIN_WIDTH = 720f
    const val HEIGHT = 400f

    /** Sprites are drawn at twice their pixel size. */
    const val SPRITE_SCALE = 2f
    const val PIXELS_PER_METRE = 24f

    const val ROAD_BOTTOM = 24f
    const val ROAD_HEIGHT = 160f
    const val ROAD_TOP = ROAD_BOTTOM + ROAD_HEIGHT
    private const val KERB = 6f
    const val LANE_HEIGHT = 50f

    /** Horizontal centre of the rickshaw on screen. */
    const val RICKSHAW_X = 150f

    const val SHOPS_BOTTOM = ROAD_TOP
    const val SKYLINE_BOTTOM = ROAD_TOP + 20f

    /** The far skyline is drawn at sprite scale so it reads above the shop row. */
    const val SKYLINE_SCALE = 2f

    /** Parallax factors: how fast each layer scrolls relative to the road. */
    const val SKYLINE_PARALLAX = 0.15f
    const val SHOPS_PARALLAX = 0.5f

    /** Where wheels touch the road in [lanePosition] (fractional during a lane change). */
    fun laneBaseY(lanePosition: Float): Float = ROAD_BOTTOM + KERB + 6f + LANE_HEIGHT * lanePosition

    fun metresToPixels(metres: Float): Float = metres * PIXELS_PER_METRE

    /** Left edge on screen of something whose rear end is [x] metres ahead of the rickshaw's centre. */
    fun screenXForRear(x: Float): Float = RICKSHAW_X + metresToPixels(x)

    /**
     * Offset in [0, tileWidth) for a repeating layer after the road has scrolled
     * [distance] metres, scaled by [parallax].
     */
    fun tileOffset(distance: Float, parallax: Float, tileWidth: Float): Float {
        val scrolled = metresToPixels(distance) * parallax
        return scrolled - floor(scrolled / tileWidth) * tileWidth
    }

    fun spriteName(kind: ObstacleKind): String = when (kind) {
        ObstacleKind.BUS -> "bus"
        ObstacleKind.CNG -> "cng"
        ObstacleKind.COW -> "cow"
        ObstacleKind.POTHOLE -> "pothole"
        ObstacleKind.PUDDLE -> "puddle"
        ObstacleKind.REPAIR_KIT -> "repair_kit"
    }

    /** Flat things are drawn on the road surface, below everything else in their lane. */
    fun isFlat(kind: ObstacleKind): Boolean = kind == ObstacleKind.POTHOLE || kind == ObstacleKind.PUDDLE
}
