package com.rhasan.riksharace.logic

/**
 * Things on the road. [ownSpeed] is how fast the thing itself travels in the
 * player's direction; slower traffic is overtaken, parked things approach at
 * full speed.
 */
enum class ObstacleKind(
    val damage: Float,
    val length: Float,
    val ownSpeed: Float,
    val jumpable: Boolean,
    val isPickup: Boolean = false,
) {
    BUS(damage = 45f, length = 7f, ownSpeed = 6f, jumpable = false),
    CNG(damage = 25f, length = 2.6f, ownSpeed = 8f, jumpable = false),
    COW(damage = 20f, length = 2.2f, ownSpeed = 0f, jumpable = true),
    POTHOLE(damage = 15f, length = 1.4f, ownSpeed = 0f, jumpable = true),
    PUDDLE(damage = 8f, length = 2f, ownSpeed = 0f, jumpable = true),
    REPAIR_KIT(damage = 0f, length = 1f, ownSpeed = 0f, jumpable = false, isPickup = true);

    val isVehicle: Boolean get() = ownSpeed > 0f

    companion object {
        val hazards: List<ObstacleKind> = entries.filter { !it.isPickup }
    }
}

/** An obstacle in a lane; [x] is the distance of its rear end ahead of the rickshaw's centre. */
class Obstacle(val kind: ObstacleKind, val lane: Int, var x: Float) {
    /** Set once the obstacle has hit the rickshaw or been collected. */
    var consumed: Boolean = false

    val front: Float get() = x + kind.length

    fun advance(playerSpeed: Float, dt: Float) {
        x -= (playerSpeed - kind.ownSpeed) * dt
    }

    /** True when this obstacle overlaps the rickshaw along the road. */
    fun overlapsRickshaw(): Boolean {
        val half = Tuning.RICKSHAW_LENGTH / 2
        return x < half && front > -half
    }

    /** True when this obstacle would collide with [rickshaw] right now. */
    fun collidesWith(rickshaw: Rickshaw): Boolean {
        if (consumed || rickshaw.occupiedLane != lane || !overlapsRickshaw()) return false
        if (kind.jumpable && rickshaw.isAirborne) return false
        return true
    }
}
