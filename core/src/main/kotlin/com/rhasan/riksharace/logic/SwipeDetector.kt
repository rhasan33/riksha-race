package com.rhasan.riksharace.logic

import kotlin.math.abs

/**
 * Turns raw touches into player actions: swipe up or down to change lane,
 * tap to jump. Coordinates are screen pixels with y growing downwards.
 */
class SwipeDetector(
    /** Minimum vertical travel for a swipe, as a fraction of screen height. */
    private val swipeFraction: Float = 0.06f,
    /** A touch longer than this is neither a tap nor a swipe. */
    private val maxGestureMillis: Long = 600,
) {
    private var startX = 0f
    private var startY = 0f
    private var startTime = 0L
    private var down = false

    fun touchDown(x: Float, y: Float, timeMillis: Long) {
        startX = x
        startY = y
        startTime = timeMillis
        down = true
    }

    fun touchUp(x: Float, y: Float, timeMillis: Long, screenHeight: Float): PlayerAction? {
        if (!down) return null
        down = false
        if (timeMillis - startTime > maxGestureMillis) return null

        val dx = x - startX
        val dy = y - startY
        val threshold = screenHeight * swipeFraction
        return when {
            abs(dy) >= threshold && abs(dy) >= abs(dx) ->
                if (dy < 0) PlayerAction.STEER_UP else PlayerAction.STEER_DOWN
            abs(dx) < threshold && abs(dy) < threshold -> PlayerAction.JUMP
            else -> null
        }
    }
}
