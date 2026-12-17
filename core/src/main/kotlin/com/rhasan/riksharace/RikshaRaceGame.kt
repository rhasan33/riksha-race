package com.rhasan.riksharace

import com.badlogic.gdx.ApplicationAdapter
import com.badlogic.gdx.Gdx
import com.badlogic.gdx.Input
import com.badlogic.gdx.InputAdapter
import com.badlogic.gdx.graphics.OrthographicCamera
import com.badlogic.gdx.graphics.g2d.SpriteBatch
import com.badlogic.gdx.utils.ScreenUtils
import com.badlogic.gdx.utils.TimeUtils
import com.badlogic.gdx.utils.viewport.ExtendViewport
import com.rhasan.riksharace.logic.GameEvent
import com.rhasan.riksharace.logic.GameSession
import com.rhasan.riksharace.logic.GameWorld
import com.rhasan.riksharace.logic.HighScore
import com.rhasan.riksharace.logic.Phase
import com.rhasan.riksharace.logic.PlayerAction
import com.rhasan.riksharace.logic.SwipeDetector
import com.rhasan.riksharace.view.Layout
import com.rhasan.riksharace.view.Particles
import com.rhasan.riksharace.view.ScreenShake

/** Entry point shared by every platform launcher. */
class RikshaRaceGame : ApplicationAdapter() {
    private lateinit var assets: Assets
    private lateinit var batch: SpriteBatch
    private lateinit var renderer: GameRenderer
    private lateinit var session: GameSession
    private val camera = OrthographicCamera()
    private val viewport = ExtendViewport(Layout.MIN_WIDTH, Layout.HEIGHT, Layout.MIN_WIDTH * 2.5f, Layout.HEIGHT, camera)
    private val particles = Particles()
    private val shake = ScreenShake()
    private val swipes = SwipeDetector()
    private var animTime = 0f
    private var smokeTimer = 0f

    override fun create() {
        assets = Assets()
        batch = SpriteBatch()
        renderer = GameRenderer(assets, batch)
        session = GameSession(HighScore(PreferencesScoreStore())) { GameWorld() }
        Gdx.input.inputProcessor = Controls()
        assets.music.play()
    }

    override fun resize(width: Int, height: Int) {
        viewport.update(width, height, true)
    }

    override fun render() {
        val dt = Gdx.graphics.deltaTime.coerceAtMost(1f / 20f)
        val frame = session.update(dt)
        frame.sounds.forEach(assets::play)
        frame.events.forEach(::react)
        updateEffects(dt)

        camera.position.set(viewport.worldWidth / 2 + shake.offsetX, viewport.worldHeight / 2 + shake.offsetY, 0f)
        viewport.apply()
        ScreenUtils.clear(0.1f, 0.08f, 0.1f, 1f)
        batch.projectionMatrix = camera.combined
        batch.begin()
        renderer.draw(session, particles, viewport.worldWidth, animTime)
        batch.end()
    }

    private fun react(event: GameEvent) {
        val rickshaw = session.world.rickshaw
        val y = Layout.laneBaseY(rickshaw.lanePosition) + 24f
        when (event) {
            is GameEvent.Hit -> {
                shake.add(event.kind.damage / 50f)
                particles.sparks(Layout.RICKSHAW_X + 24f, y)
                Gdx.input.vibrate((event.kind.damage * 3).toInt())
            }
            GameEvent.Wrecked -> {
                shake.add(1f)
                particles.sparks(Layout.RICKSHAW_X, y, count = 40)
                Gdx.input.vibrate(400)
            }
            else -> Unit
        }
    }

    private fun updateEffects(dt: Float) {
        val world = session.world
        if (session.phase == Phase.PLAYING) animTime += dt * world.speed / 10f
        shake.update(dt)
        particles.update(dt)
        // A badly damaged rickshaw smokes, more as it gets worse.
        val damage = world.rickshaw.damageFraction
        if (damage >= 0.5f) {
            smokeTimer -= dt
            if (smokeTimer <= 0f) {
                smokeTimer = 0.25f - 0.18f * damage
                val r = world.rickshaw
                particles.smoke(Layout.RICKSHAW_X - 20f, Layout.laneBaseY(r.lanePosition) + 20f + Layout.metresToPixels(r.height))
            }
        }
    }

    private inner class Controls : InputAdapter() {
        override fun touchDown(screenX: Int, screenY: Int, pointer: Int, button: Int): Boolean {
            if (pointer == 0) swipes.touchDown(screenX.toFloat(), screenY.toFloat(), TimeUtils.millis())
            return true
        }

        override fun touchUp(screenX: Int, screenY: Int, pointer: Int, button: Int): Boolean {
            if (pointer != 0) return true
            swipes.touchUp(screenX.toFloat(), screenY.toFloat(), TimeUtils.millis(), Gdx.graphics.height.toFloat())
                ?.let(session::input)
            return true
        }

        override fun keyDown(keycode: Int): Boolean {
            val action = when (keycode) {
                Input.Keys.UP, Input.Keys.W -> PlayerAction.STEER_UP
                Input.Keys.DOWN, Input.Keys.S -> PlayerAction.STEER_DOWN
                Input.Keys.SPACE, Input.Keys.ENTER -> PlayerAction.JUMP
                else -> return false
            }
            session.input(action)
            return true
        }
    }

    override fun dispose() {
        batch.dispose()
        assets.dispose()
    }
}
