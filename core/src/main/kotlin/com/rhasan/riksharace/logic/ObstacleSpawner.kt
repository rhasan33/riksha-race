package com.rhasan.riksharace.logic

import kotlin.random.Random

/**
 * Places new obstacles ahead of the rickshaw as it travels.
 *
 * Fairness rule: there is always at least one lane the player can use. Slow
 * vehicles stay on screen for a while, so a lane holding a vehicle is treated
 * as blocked and new rows never fill every remaining lane.
 */
class ObstacleSpawner(
    private val random: Random,
    private val laneCount: Int = Tuning.LANE_COUNT,
) {
    /** Distance travelled at which the next row of obstacles appears. */
    var nextSpawnDistance: Float = Tuning.MAX_GAP
        private set

    fun update(distance: Float, difficulty: Float, existing: List<Obstacle>): List<Obstacle> {
        if (distance < nextSpawnDistance) return emptyList()
        val d = difficulty.coerceIn(0f, 1f)
        nextSpawnDistance = distance + gapFor(d)
        return spawnRow(d, existing)
    }

    internal fun gapFor(difficulty: Float): Float =
        Tuning.MAX_GAP + (Tuning.MIN_GAP - Tuning.MAX_GAP) * difficulty + random.nextFloat() * Tuning.GAP_JITTER

    private fun spawnRow(difficulty: Float, existing: List<Obstacle>): List<Obstacle> {
        val blocked = existing.filter { it.kind.isVehicle && !it.consumed && it.front > 0f }.map { it.lane }.toSet()
        val open = (0 until laneCount).filter { it !in blocked }.shuffled(random)
        // Leave at least one lane free across vehicles and this row.
        val maxInRow = open.size - 1
        if (maxInRow <= 0) return emptyList()

        val wantTwo = random.nextFloat() < 0.25f + 0.45f * difficulty
        val count = if (wantTwo) minOf(2, maxInRow) else 1
        return open.take(count).map { lane -> Obstacle(pickKind(), lane, Tuning.SPAWN_AHEAD) }
    }

    private fun pickKind(): ObstacleKind {
        if (random.nextFloat() < Tuning.REPAIR_CHANCE) return ObstacleKind.REPAIR_KIT
        return WEIGHTED[random.nextInt(WEIGHTED.size)]
    }

    private companion object {
        val WEIGHTS = mapOf(
            ObstacleKind.BUS to 2,
            ObstacleKind.CNG to 3,
            ObstacleKind.COW to 2,
            ObstacleKind.POTHOLE to 3,
            ObstacleKind.PUDDLE to 2,
        )
        val WEIGHTED: List<ObstacleKind> = WEIGHTS.flatMap { (kind, weight) -> List(weight) { kind } }
    }
}
