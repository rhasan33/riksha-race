package com.rhasan.riksharace.logic

import kotlin.math.abs
import kotlin.math.min
import kotlin.math.roundToInt

/** The player's rickshaw: lane position, jumping and damage. */
class Rickshaw(val laneCount: Int = Tuning.LANE_COUNT) {
    /** The lane the rickshaw is steering towards. */
    var lane: Int = laneCount / 2
        private set

    /** Continuous lane position, used for smooth movement between lanes. */
    var lanePosition: Float = lane.toFloat()
        private set

    /** The lane the rickshaw physically occupies right now. */
    val occupiedLane: Int get() = lanePosition.roundToInt()

    private var jumpTime = -1f
    val isAirborne: Boolean get() = jumpTime >= 0f

    /** Height above the road in metres; a parabola over the jump. */
    val height: Float
        get() {
            if (!isAirborne) return 0f
            val t = jumpTime / Tuning.JUMP_DURATION
            return 4f * Tuning.JUMP_HEIGHT * t * (1f - t)
        }

    var damage: Float = 0f
        private set
    val isWrecked: Boolean get() = damage >= Tuning.MAX_DAMAGE
    val damageFraction: Float get() = min(damage / Tuning.MAX_DAMAGE, 1f)

    var invulnerableFor: Float = 0f
        private set
    val isInvulnerable: Boolean get() = invulnerableFor > 0f

    /** Steers one lane up (+1) or down (-1). Returns false at the edge of the road. */
    fun steer(direction: Int): Boolean {
        require(direction == 1 || direction == -1) { "direction must be 1 or -1" }
        val target = lane + direction
        if (target !in 0 until laneCount) return false
        lane = target
        return true
    }

    /** Starts a jump. Returns false if already in the air. */
    fun jump(): Boolean {
        if (isAirborne) return false
        jumpTime = 0f
        return true
    }

    fun update(dt: Float) {
        val diff = lane - lanePosition
        val step = Tuning.LANE_SWITCH_SPEED * dt
        lanePosition = if (abs(diff) <= step) lane.toFloat() else lanePosition + step * Math.signum(diff)

        if (isAirborne) {
            jumpTime += dt
            if (jumpTime >= Tuning.JUMP_DURATION) jumpTime = -1f
        }
        if (invulnerableFor > 0f) invulnerableFor = maxOf(0f, invulnerableFor - dt)
    }

    /** Applies damage unless recently hit. Returns true if damage was taken. */
    fun takeDamage(amount: Float): Boolean {
        if (isInvulnerable || isWrecked) return false
        damage = min(Tuning.MAX_DAMAGE, damage + amount)
        invulnerableFor = Tuning.INVULNERABLE_AFTER_HIT
        return true
    }

    fun repair(amount: Float) {
        damage = maxOf(0f, damage - amount)
    }
}
