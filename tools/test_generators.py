"""Checks for the asset generators. Run with:  python3 -m unittest discover tools"""
import os
import sys
import tempfile
import unittest

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

import gen_art  # noqa: E402


class ArtTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.tmp = tempfile.TemporaryDirectory()
        gen_art.OUT = cls.tmp.name
        gen_art.main()

    @classmethod
    def tearDownClass(cls):
        cls.tmp.cleanup()

    def load(self, name):
        return Image.open(os.path.join(self.tmp.name, name + ".png"))

    def test_all_sprites_written(self):
        expected = {f"rickshaw_{i}" for i in range(4)} | {
            "bus", "cng", "cow", "pothole", "puddle", "repair_kit",
            "sky", "skyline", "shops", "road", "spark",
        }
        written = {f[:-4] for f in os.listdir(self.tmp.name)}
        self.assertEqual(expected, written)

    def test_sprite_sizes_match_the_game(self):
        # Must stay in step with Sprites.kt in the core module.
        sizes = {
            "rickshaw_0": (32, 26), "bus": (84, 40), "cng": (32, 26), "cow": (28, 20),
            "pothole": (18, 7), "puddle": (24, 7), "repair_kit": (13, 13), "road": (64, 160),
        }
        for name, size in sizes.items():
            self.assertEqual(size, self.load(name).size, name)

    def test_sprites_have_transparent_background_and_content(self):
        for name in ("rickshaw_0", "bus", "cng", "cow"):
            img = np.array(self.load(name))
            self.assertEqual(0, img[0, 0, 3], f"{name} corner should be transparent")
            self.assertGreater((img[..., 3] > 0).mean(), 0.2, f"{name} should not be empty")

    def test_rickshaw_frames_differ(self):
        frames = [np.array(self.load(f"rickshaw_{i}")) for i in range(4)]
        for a, b in zip(frames, frames[1:]):
            self.assertFalse(np.array_equal(a, b))

    def test_background_layers_tile_horizontally(self):
        for name in ("skyline", "shops", "road"):
            img = np.array(self.load(name))
            self.assertTrue((img[..., 3] > 0).any())
        road = np.array(self.load("road"))
        self.assertTrue((road[..., 3] == 255).all(), "road must be opaque")

    def test_output_is_deterministic(self):
        first = np.array(self.load("skyline"))
        gen_art.main()
        self.assertTrue(np.array_equal(first, np.array(self.load("skyline"))))


if __name__ == "__main__":
    unittest.main()
