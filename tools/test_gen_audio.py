"""Checks for the asset generators. Run with:  python3 -m unittest discover tools"""
import os
import sys
import tempfile
import unittest
import wave

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import gen_audio  # noqa: E402


class AudioTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        gen_audio.OUT = cls.tmp.name
        gen_audio.main()

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def read(self, name):
        with wave.open(os.path.join(self.tmp.name, name + ".wav")) as w:
            self.assertEqual(1, w.getnchannels())
            self.assertEqual(2, w.getsampwidth())
            self.assertEqual(gen_audio.RATE, w.getframerate())
            data = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2")
        return data

    def test_all_sounds_written(self):
        expected = {"bell", "horn", "crash", "jump", "steer", "repair", "game_over", "bonus", "tick", "go", "finish", "music"}
        self.assertEqual(expected, {f[:-4] for f in os.listdir(self.tmp.name)})

    def test_effects_are_short_audible_and_unclipped(self):
        for name in ("bell", "horn", "crash", "jump", "steer", "repair", "game_over", "bonus", "tick", "go", "finish"):
            data = self.read(name)
            seconds = len(data) / gen_audio.RATE
            self.assertTrue(0.1 <= seconds <= 1.5, f"{name} lasts {seconds}s")
            self.assertGreater(np.abs(data).max(), 20000, name)
            self.assertLess(np.abs(data).max(), 32767, name)

    def test_music_loops_cleanly(self):
        data = self.read("music").astype(float)
        seconds = len(data) / gen_audio.RATE
        self.assertTrue(15 <= seconds <= 20, f"music lasts {seconds}s")
        self.assertLess(abs(data[0]), 50)
        self.assertLess(abs(data[-1]), 50)
        quarter = len(data) // 4
        for k in range(4):
            chunk = data[k * quarter:(k + 1) * quarter]
            self.assertGreater(np.sqrt(np.mean(chunk ** 2)), 1000, "no silent stretches")


if __name__ == "__main__":
    unittest.main()
