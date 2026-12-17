package com.rhasan.riksharace.logic

import kotlin.random.Random

enum class PlayerAction { STEER_UP, STEER_DOWN, JUMP }

/** Things that happened during an update, for sound, effects and HUD. */
sealed interface GameEvent {
    data class Steered(val lane: Int) : GameEvent
    data object Jumped : GameEvent
    data class Hit(val kind: ObstacleKind, val damage: Float) : GameEvent
    data object Repaired : GameEvent
    data object Wrecked : GameEvent
}

/** The whole simulation: rickshaw, traffic, speed and score. Rendering-free. */
class GameWorld(
    random: Random = Random.Default,
    val laneCount: Int = Tuning.LANE_COUNT,
) {
    val rickshaw = Rickshaw(laneCount)
    private val spawner = ObstacleSpawner(random, laneCount)
    private val _obstacles = mutableListOf<Obstacle>()
    val obstacles: List<Obstacle> get() = _obstacles

    var elapsed = 0f
        private set
    var distance = 0f
        private set
    private var slowdownFor = 0f

    val isOver: Boolean get() = rickshaw.isWrecked

    /** Difficulty ramps from 0 to 1 over [Tuning.TIME_TO_MAX_DIFFICULTY]. */
    val difficulty: Float get() = (elapsed / Tuning.TIME_TO_MAX_DIFFICULTY).coerceAtMost(1f)

    /** Cruising speed before any hit slowdown. */
    val cruiseSpeed: Float
        get() = (Tuning.START_SPEED + Tuning.ACCELERATION * elapsed).coerceAtMost(Tuning.MAX_SPEED)

    val speed: Float get() = if (slowdownFor > 0f) cruiseSpeed * Tuning.HIT_SLOWDOWN_FACTOR else cruiseSpeed

    /** One point per metre travelled. */
    val score: Int get() = distance.toInt()

    private val pending = mutableListOf<GameEvent>()

    /** Queues a player action; it is applied immediately and reported by the next [update]. */
    fun perform(action: PlayerAction) {
        if (isOver) return
        when (action) {
            PlayerAction.STEER_UP -> if (rickshaw.steer(1)) pending += GameEvent.Steered(rickshaw.lane)
            PlayerAction.STEER_DOWN -> if (rickshaw.steer(-1)) pending += GameEvent.Steered(rickshaw.lane)
            PlayerAction.JUMP -> if (rickshaw.jump()) pending += GameEvent.Jumped
        }
    }

    fun update(dt: Float): List<GameEvent> {
        val events = pending.toMutableList()
        pending.clear()
        if (isOver) return events

        val currentSpeed = speed
        elapsed += dt
        distance += currentSpeed * dt
        if (slowdownFor > 0f) slowdownFor = maxOf(0f, slowdownFor - dt)

        rickshaw.update(dt)
        _obstacles.forEach { it.advance(currentSpeed, dt) }
        _obstacles.removeAll { it.front < Tuning.DESPAWN_BEHIND || it.x > Tuning.SPAWN_AHEAD * 2 }
        _obstacles += spawner.update(distance, difficulty, _obstacles)

        for (obstacle in _obstacles) {
            if (!obstacle.collidesWith(rickshaw)) continue
            if (obstacle.kind.isPickup) {
                obstacle.consumed = true
                rickshaw.repair(Tuning.REPAIR_AMOUNT)
                events += GameEvent.Repaired
            } else if (rickshaw.takeDamage(obstacle.kind.damage)) {
                obstacle.consumed = true
                slowdownFor = Tuning.HIT_SLOWDOWN_TIME
                events += GameEvent.Hit(obstacle.kind, rickshaw.damage)
                if (rickshaw.isWrecked) {
                    events += GameEvent.Wrecked
                    break
                }
            }
        }
        return events
    }

    /** Test hook: put an obstacle on the road. */
    internal fun place(obstacle: Obstacle) {
        _obstacles += obstacle
    }
}
