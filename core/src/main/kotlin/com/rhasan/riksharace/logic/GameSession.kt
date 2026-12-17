package com.rhasan.riksharace.logic

enum class Phase { READY, PLAYING, OVER }

enum class Sfx { BELL, HORN, CRASH, JUMP, REPAIR, GAME_OVER }

/**
 * Ties the run together: the title screen, playing, the game-over screen and
 * restarting, plus which sounds to play for what happened.
 */
class GameSession(
    private val highScore: HighScore,
    private val newWorld: () -> GameWorld,
) {
    var phase = Phase.READY
        private set
    var world: GameWorld = newWorld()
        private set

    /** Seconds since the game ended; restart is ignored briefly so a panicked tap does not skip the score. */
    var timeOver = 0f
        private set
    var isNewRecord = false
        private set
    val best: Int get() = highScore.best

    private val honked = mutableSetOf<Obstacle>()

    fun input(action: PlayerAction) {
        when (phase) {
            Phase.READY -> phase = Phase.PLAYING
            Phase.PLAYING -> world.perform(action)
            Phase.OVER -> if (timeOver >= RESTART_DELAY) restart()
        }
    }

    private fun restart() {
        world = newWorld()
        honked.clear()
        isNewRecord = false
        timeOver = 0f
        phase = Phase.PLAYING
    }

    /** Advances the game and returns the events and the sounds they call for. */
    fun update(dt: Float): Frame {
        if (phase == Phase.OVER) timeOver += dt
        if (phase != Phase.PLAYING) return Frame(emptyList(), emptyList())

        val events = world.update(dt)
        val sounds = events.mapNotNull(::soundFor).toMutableList()
        if (honkDue()) sounds += Sfx.HORN
        if (world.isOver) {
            phase = Phase.OVER
            isNewRecord = highScore.submit(world.score)
        }
        return Frame(events, sounds)
    }

    /** A vehicle closing in ahead in the rickshaw's lane honks once. */
    private fun honkDue(): Boolean {
        honked.retainAll(world.obstacles.toSet())
        val lane = world.rickshaw.occupiedLane
        val vehicle = world.obstacles.firstOrNull {
            it.kind.isVehicle && it.lane == lane && it.x in HONK_RANGE && it !in honked
        } ?: return false
        honked += vehicle
        return true
    }

    data class Frame(val events: List<GameEvent>, val sounds: List<Sfx>)

    companion object {
        const val RESTART_DELAY = 0.8f
        val HONK_RANGE = 4f..14f

        fun soundFor(event: GameEvent): Sfx? = when (event) {
            is GameEvent.Steered -> Sfx.BELL
            GameEvent.Jumped -> Sfx.JUMP
            is GameEvent.Hit -> Sfx.CRASH
            GameEvent.Repaired -> Sfx.REPAIR
            GameEvent.Wrecked -> Sfx.GAME_OVER
        }
    }
}
