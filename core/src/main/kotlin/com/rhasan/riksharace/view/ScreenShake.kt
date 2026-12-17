package com.rhasan.riksharace.view

import kotlin.math.sin

/** Camera shake driven by "trauma" that decays over time. */
class ScreenShake(private val maxOffset: Float = 10f, private val decayPerSecond: Float = 1.8f) {
    var trauma = 0f
        private set
    private var time = 0f

    fun add(amount: Float) {
        trauma = (trauma + amount).coerceIn(0f, 1f)
    }

    fun update(dt: Float) {
        time += dt
        trauma = (trauma - decayPerSecond * dt).coerceAtLeast(0f)
    }

    /** Current offset; squared trauma keeps small hits subtle. */
    val offsetX: Float get() = maxOffset * trauma * trauma * sin(time * 71f)
    val offsetY: Float get() = maxOffset * trauma * trauma * sin(time * 53f + 1.3f)
}
