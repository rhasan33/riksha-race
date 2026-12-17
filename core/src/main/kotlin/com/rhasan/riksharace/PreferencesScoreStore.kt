package com.rhasan.riksharace

import com.badlogic.gdx.Gdx
import com.rhasan.riksharace.logic.ScoreStore

/** Keeps the best score in the platform's preferences. */
class PreferencesScoreStore : ScoreStore {
    private val prefs = Gdx.app.getPreferences("riksha-race")

    override fun load(): Int = prefs.getInteger(KEY, 0)

    override fun save(score: Int) {
        prefs.putInteger(KEY, score)
        prefs.flush()
    }

    private companion object {
        const val KEY = "best"
    }
}
