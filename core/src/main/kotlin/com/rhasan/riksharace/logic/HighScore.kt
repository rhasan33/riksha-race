package com.rhasan.riksharace.logic

/** Where the best score is kept between sessions. */
interface ScoreStore {
    fun load(): Int
    fun save(score: Int)
}

/** Tracks the best score and persists new records. */
class HighScore(private val store: ScoreStore) {
    var best: Int = store.load()
        private set

    /** Records [score]; returns true if it is a new best. */
    fun submit(score: Int): Boolean {
        if (score <= best) return false
        best = score
        store.save(score)
        return true
    }
}
