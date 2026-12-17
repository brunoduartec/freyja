"""Sons PROVISÓRIOS da virada do dia (spec 221), sintetizados aqui, sem material de terceiros.
python3 Source/Audio/ViradaDoDia/gerar.py
"""
from pathlib import Path
import wave
import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parents[3] / "Freyja/Assets/_Project/Audio/Provisorio"
rng = np.random.default_rng(221)


def voice(pitch, formants):
    """Som vozeado: harmônicos de `pitch` (Hz por amostra) realçados pelos formantes."""
    phase = 2 * np.pi * np.cumsum(pitch) / RATE
    out = np.zeros_like(pitch)
    for n in range(1, 22):
        f = pitch * n
        gain = sum(g * np.exp(-((f - c) / w) ** 2) for c, w, g in formants) + .12 / n
        out += np.where(f < RATE * .45, gain, 0) * np.sin(n * phase)
    return out


def syllable(seconds, points, vibrato=0., attack=.02, release=.05):
    t = np.arange(int(seconds * RATE)) / RATE
    x, y = zip(*points)
    pitch = np.interp(t / seconds, x, y) * (1 + vibrato * np.sin(2 * np.pi * 9 * t))
    s = voice(pitch, ((1150, 420, 1.), (2300, 500, .55), (3500, 700, .25)))
    s += rng.normal(0, .12, t.size) * np.abs(np.sin(np.pi * np.cumsum(pitch) / RATE))
    return s * np.clip(t / attack, 0, 1) * np.clip((seconds - t) / release, 0, 1)


def place(track, at, sound, gain=1.):
    i = int(at * RATE)
    track[i:i + sound.size] += gain * sound[:track.size - i]


def crow():
    """Sílabas alinhadas a Galo_Canto: cabeça no alto de 0,8 s a 1,93 s."""
    track = np.zeros(int(2.8 * RATE))
    place(track, .40, syllable(.13, ((0, 430), (.5, 560), (1, 500))), .6)
    place(track, .57, syllable(.12, ((0, 520), (.5, 640), (1, 600))), .7)
    place(track, .74, syllable(.24, ((0, 700), (.4, 880), (1, 820))), .9)
    place(track, 1.02, syllable(1.05, ((0, 820), (.12, 960), (.6, 900), (1, 560)), .012, release=.35))
    return track


def echo(x, delay, gain, count):
    out = x.copy()
    for n in range(1, count + 1):
        d = int(delay * n * RATE)
        out[d:] += x[:-d] * gain ** n
    return out


def save(name, x, peak):
    fade = int(.02 * RATE)
    x[-fade:] *= np.linspace(1, 0, fade)
    x = np.tanh(1.4 * x / np.abs(x).max())
    x = x / np.abs(x).max() * peak
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / name), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(x.size / RATE, 2), "s")


normal = crow()
save("GaloCanto_Provisorio.wav", echo(normal, .11, .22, 3), .7)

size = int(3.4 * RATE)
t = np.arange(size) / RATE
slow = np.interp(np.arange(size) * .58, np.arange(normal.size), normal, right=0)  # quase uma oitava abaixo
lower = np.interp(np.arange(size) * .545, np.arange(normal.size), normal, right=0)
throat = (slow + .9 * lower) * (1 + .6 * np.sin(2 * np.pi * 27 * t))
drone = sum(np.sin(2 * np.pi * f * t + p) for f, p in ((46, 0), (48.7, 1), (69, 2), (97.5, .5)))
drone *= np.clip(t / .5, 0, 1) * np.clip((3.4 - t) / .9, 0, 1)
shriek = sum(np.sin(2 * np.pi * np.cumsum(f * (1 + .02 * np.sin(2 * np.pi * 5.3 * t)) * (1 - .05 * t)) / RATE) for f in (1480, 1568, 2093))
shriek *= np.exp(-((t - 1.6) / .7) ** 2)
hiss = np.convolve(rng.normal(0, 1, size), np.ones(9) / 9, "same") * np.exp(-((t - 1.5) / .9) ** 2)
mix = throat / np.abs(throat).max() + .16 * drone + .07 * shriek + .35 * hiss
save("GaloPossuido_Provisorio.wav", echo(mix, .19, .42, 5), .75)
