package com.rhasan.riksharace

import com.badlogic.gdx.Gdx
import com.badlogic.gdx.audio.Music
import com.badlogic.gdx.audio.Sound
import com.badlogic.gdx.graphics.Color
import com.badlogic.gdx.graphics.Pixmap
import com.badlogic.gdx.graphics.Texture
import com.badlogic.gdx.graphics.g2d.BitmapFont
import com.badlogic.gdx.utils.Disposable
import com.rhasan.riksharace.logic.Sfx

/** Loads the generated sprites and sounds from assets/. */
class Assets : Disposable {
    private val textures = mutableMapOf<String, Texture>()

    val rickshawFrames: List<Texture> = (0 until 4).map { texture("rickshaw_$it") }
    val sky = texture("sky")
    val skyline = texture("skyline", repeat = true)
    val shops = texture("shops", repeat = true)
    val road = texture("road", repeat = true)

    /** A single white pixel, tinted to draw bars, shadows and particles. */
    val pixel: Texture = Pixmap(1, 1, Pixmap.Format.RGBA8888).run {
        setColor(Color.WHITE)
        fill()
        Texture(this).also { dispose() }
    }

    val font = BitmapFont().apply {
        region.texture.setFilter(Texture.TextureFilter.Linear, Texture.TextureFilter.Linear)
        setUseIntegerPositions(false)
    }

    private val sounds: Map<Sfx, Sound> = Sfx.entries.associateWith { sfx ->
        Gdx.audio.newSound(Gdx.files.internal("audio/${sfx.name.lowercase()}.wav"))
    }

    val music: Music = Gdx.audio.newMusic(Gdx.files.internal("audio/music.wav")).apply {
        isLooping = true
        volume = 0.45f
    }

    fun texture(name: String, repeat: Boolean = false): Texture = textures.getOrPut(name) {
        Texture(Gdx.files.internal("sprites/$name.png")).apply {
            setFilter(Texture.TextureFilter.Nearest, Texture.TextureFilter.Nearest)
            if (repeat) setWrap(Texture.TextureWrap.Repeat, Texture.TextureWrap.ClampToEdge)
        }
    }

    fun play(sfx: Sfx) {
        val volume = when (sfx) {
            Sfx.HORN -> 0.5f
            Sfx.BELL -> 0.35f
            else -> 0.8f
        }
        sounds.getValue(sfx).play(volume)
    }

    override fun dispose() {
        textures.values.forEach(Texture::dispose)
        pixel.dispose()
        font.dispose()
        sounds.values.forEach(Sound::dispose)
        music.dispose()
    }
}
