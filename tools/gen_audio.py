"""Synthesize every sound effect and the music loop for the game.

Run from anywhere:  python3 tools/gen_audio.py
Writes 16-bit mono WAV files to Assets/Audio/. Everything is generated from
oscillators, noise and a plucked-string model; no recordings are used.
"""
import os
import wave

import numpy as np

RATE = 22050
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Audio")
rng = np.random.default_rng(1234)


def t_axis(seconds):
    return np.arange(int(RATE * seconds)) / RATE


def env(n, attack=0.005, decay=0.2):
    t = np.arange(n) / RATE
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    return a * np.exp(-t / decay)


def save(name, signal, peak=0.85):
    signal = np.asarray(signal, dtype=np.float64)
    m = np.max(np.abs(signal)) or 1.0
    data = (signal / m * peak * 32767).astype("<i2")
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(data.tobytes())


def lowpass(x, alpha):
    y = np.empty_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc += alpha * (v - acc)
        y[i] = acc
    return y


# ---------------------------------------------------------------- effects
def bell():
    """Rickshaw bell: two quick metallic rings with inharmonic partials."""
    out = np.zeros(int(RATE * 0.7))
    for start in (0.0, 0.16):
        t = t_axis(0.5)
        ring = sum(a * np.sin(2 * np.pi * f * t) for f, a in ((2100, 1.0), (2100 * 2.76, 0.5), (2100 * 5.4, 0.25), (1430, 0.4)))
        ring *= env(len(t), 0.001, 0.12)
        i = int(start * RATE)
        out[i:i + len(ring)] += ring
    return out


def horn():
    """Bus horn: a detuned square-wave chord with a little wobble."""
    t = t_axis(0.55)
    wobble = 1 + 0.004 * np.sin(2 * np.pi * 7 * t)
    sig = sum(np.sign(np.sin(2 * np.pi * f * wobble * t)) for f in (330, 415, 495))
    sig = lowpass(sig, 0.25)
    shape = np.clip(t / 0.02, 0, 1) * np.clip((0.55 - t) / 0.06, 0, 1)
    return sig * shape


def crash():
    """Crash: a noise burst with a falling low thud and metal clank."""
    t = t_axis(0.6)
    noise = rng.uniform(-1, 1, len(t)) * env(len(t), 0.001, 0.12)
    thud = np.sin(2 * np.pi * (120 - 80 * t) * t) * env(len(t), 0.001, 0.18) * 1.6
    clank = np.sin(2 * np.pi * 900 * t) * np.sin(2 * np.pi * 1370 * t) * env(len(t), 0.001, 0.07)
    return lowpass(noise, 0.5) + thud + clank


def jump():
    """Jump: a quick rising chirp with a spring twang."""
    t = t_axis(0.25)
    f = 220 + 700 * t / 0.25
    phase = 2 * np.pi * np.cumsum(f) / RATE
    return np.sin(phase) * env(len(t), 0.005, 0.12) + 0.3 * np.sin(phase * 2) * env(len(t), 0.005, 0.05)


def steer():
    """Lane change: a soft whoosh of filtered noise."""
    t = t_axis(0.18)
    noise = rng.uniform(-1, 1, len(t))
    shape = np.sin(np.pi * t / t[-1])
    return lowpass(noise, 0.12) * shape


def repair():
    """Repair kit: a bright rising arpeggio."""
    out = []
    for f in (523, 659, 784, 1047):
        t = t_axis(0.09)
        out.append((np.sin(2 * np.pi * f * t) + 0.3 * np.sin(4 * np.pi * f * t)) * env(len(t), 0.002, 0.06))
    return np.concatenate(out)


def bonus():
    """Score bonus: a short two-note coin chime with a shimmer."""
    out = []
    for f, secs in ((988, 0.07), (1319, 0.22)):
        t = t_axis(secs)
        tone = np.sin(2 * np.pi * f * t) + 0.4 * np.sin(2 * np.pi * 2.01 * f * t)
        out.append(tone * env(len(t), 0.002, secs * 0.6))
    return np.concatenate(out)


def tick():
    """Countdown beep: one short, clear tone."""
    t = t_axis(0.12)
    return np.sin(2 * np.pi * 880 * t) * env(len(t), 0.002, 0.07)


def go():
    """Race start: a higher, longer tone that rises."""
    t = t_axis(0.45)
    freq = 1175 + 300 * t
    return (np.sin(2 * np.pi * freq * t) + 0.3 * np.sin(4 * np.pi * freq * t)) * env(len(t), 0.003, 0.3)


def finish():
    """Finish line: a quick rising fanfare of four notes."""
    out = []
    for f, secs in ((523, 0.12), (659, 0.12), (784, 0.12), (1047, 0.5)):
        t = t_axis(secs)
        tone = np.sin(2 * np.pi * f * t) + 0.35 * np.sin(4 * np.pi * f * t)
        out.append(tone * env(len(t), 0.003, secs * 0.7))
    return np.concatenate(out)


def game_over():
    """Wreck: a descending, wobbling tone sliding into a final clunk."""
    t = t_axis(1.3)
    f = 440 * np.exp(-t * 1.4) * (1 + 0.03 * np.sin(2 * np.pi * 6 * t))
    phase = 2 * np.pi * np.cumsum(f) / RATE
    tone = np.sign(np.sin(phase)) * 0.5 * np.clip((1.3 - t) / 0.3, 0, 1)
    tone = lowpass(tone, 0.2)
    clunk = np.zeros_like(t)
    k = int(1.0 * RATE)
    n = len(t) - k
    clunk[k:] = np.sin(2 * np.pi * 70 * t[:n]) * env(n, 0.001, 0.1) * 2
    return tone + clunk


# ---------------------------------------------------------------- music
def pluck(freq, seconds, brightness=0.5):
    """Karplus-Strong plucked string, like a dotara."""
    n = int(RATE * seconds)
    period = int(RATE / freq)
    buf = rng.uniform(-1, 1, period)
    out = np.empty(n)
    for i in range(n):
        out[i] = buf[i % period]
        nxt = buf[(i + 1) % period]
        buf[i % period] = 0.996 * (brightness * buf[i % period] + (1 - brightness) * nxt)
    return out


def tabla(kind, seconds=0.35):
    t = t_axis(seconds)
    if kind == "dha":   # bass + rim
        f = 95 * (1 + 0.6 * np.exp(-t * 25))
        bass = np.sin(2 * np.pi * np.cumsum(f) / RATE) * env(len(t), 0.002, 0.18)
        return bass + 0.5 * np.sin(2 * np.pi * 520 * t) * env(len(t), 0.001, 0.08)
    if kind == "na":    # ringing treble stroke
        return (np.sin(2 * np.pi * 520 * t) + 0.4 * np.sin(2 * np.pi * 1040 * t)) * env(len(t), 0.001, 0.1)
    # "ta": short dry slap
    return lowpass(rng.uniform(-1, 1, len(t)), 0.35) * env(len(t), 0.001, 0.03)


def music():
    bpm = 112
    beat = 60 / bpm
    bars = 8
    total = int(RATE * beat * 4 * bars)
    out = np.zeros(total + RATE)

    def place(sig, at_beats, gain):
        i = int(at_beats * beat * RATE)
        out[i:i + len(sig)] += sig[: max(0, len(out) - i)] * gain

    # Scale: D major pentatonic flavour with a flat 7th for a folk feel
    d = 293.66
    ratio = {"s": 1, "r": 9 / 8, "g": 5 / 4, "m": 4 / 3, "p": 3 / 2, "d": 5 / 3, "n": 16 / 9, "S": 2, "R": 9 / 4}
    melody = [
        ("s", 1), ("r", 0.5), ("g", 0.5), ("p", 1), ("g", 1),
        ("p", 0.5), ("d", 0.5), ("p", 0.5), ("g", 0.5), ("r", 1), ("s", 1),
        ("g", 0.5), ("p", 0.5), ("d", 1), ("S", 1), ("d", 0.5), ("p", 0.5),
        ("g", 1), ("r", 0.5), ("g", 0.5), ("s", 2),
    ]  # 16 beats; played twice
    pos = 0.0
    for _ in range(2):
        for note, length in melody:
            place(pluck(d * ratio[note], beat * length + 0.4), pos, 0.55)
            pos += length

    # drone on the tonic and fifth every bar
    for bar in range(bars):
        place(pluck(d / 2, beat * 4 + 0.3, 0.3), bar * 4, 0.35)
        place(pluck(d * 3 / 4, beat * 2, 0.3), bar * 4 + 2, 0.2)

    # keherwa-style tabla pattern: dha ge na ti | na ka dhi na
    pattern = ["dha", "ta", "na", "ta", "na", "ta", "dha", "na"]
    for bar in range(bars):
        for k, stroke in enumerate(pattern):
            place(tabla(stroke), bar * 4 + k * 0.5, 0.5)

    out = out[:total]
    fade = int(0.01 * RATE)  # tiny fades so the loop point does not click
    out[:fade] *= np.linspace(0, 1, fade)
    out[-fade:] *= np.linspace(1, 0, fade)
    return out


def main():
    effects = {
        "bell": bell, "horn": horn, "crash": crash, "jump": jump,
        "steer": steer, "repair": repair, "game_over": game_over, "bonus": bonus,
        "tick": tick, "go": go, "finish": finish,
    }
    for name, fn in effects.items():
        save(name, fn())
    save("music", music(), peak=0.6)


if __name__ == "__main__":
    main()
