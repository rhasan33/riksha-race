package com.rhasan.riksharace.logic

/** Gameplay numbers in one place. Distances are metres, times are seconds. */
object Tuning {
    const val LANE_COUNT = 3

    const val START_SPEED = 10f
    const val MAX_SPEED = 24f
    const val ACCELERATION = 0.12f

    const val LANE_SWITCH_SPEED = 6f
    const val JUMP_DURATION = 0.75f
    const val JUMP_HEIGHT = 1.6f

    const val MAX_DAMAGE = 100f
    const val INVULNERABLE_AFTER_HIT = 1.0f
    const val HIT_SLOWDOWN_FACTOR = 0.6f
    const val HIT_SLOWDOWN_TIME = 1.2f

    /** The rickshaw spans this many metres along the road, centred on x = 0. */
    const val RICKSHAW_LENGTH = 2.4f

    const val SPAWN_AHEAD = 45f
    const val DESPAWN_BEHIND = -10f
    const val MAX_GAP = 20f
    const val MIN_GAP = 8f
    const val GAP_JITTER = 6f
    const val REPAIR_CHANCE = 0.06f
    const val REPAIR_AMOUNT = 20f

    /** Seconds of play before difficulty reaches its maximum. */
    const val TIME_TO_MAX_DIFFICULTY = 120f
}
