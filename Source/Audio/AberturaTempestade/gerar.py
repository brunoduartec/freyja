"""Sons PROVISÓRIOS da abertura (spec 222), sintetizados aqui, sem material de terceiros.
python3 Source/Audio/AberturaTempestade/gerar.py
"""
from pathlib import Path
import wave
import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parents[3] / "Freyja/Assets/_Project/Audio/Provisorio"
rng = np.random.default_rng(222)


def noise(seconds, low, high, tilt=0.):
    """Ruído periódico (emenda sem estalo em loop) entre `low` e `high` Hz; `tilt` escurece o timbre."""
    n = int(seconds * RATE)
    f = np.fft.rfftfreq(n, 1 / RATE)
    gain = 1 / (1 + (low / np.maximum(f, .01)) ** 4) / (1 + (f / high) ** 4) * np.maximum(f, 20.) ** -tilt
    x = np.fft.irfft(gain * np.exp(2j * np.pi * rng.random(f.size)), n)
    return x / np.abs(x).max()


def slow(seconds, parts):
    """Variação lenta e periódica, de 0 a 1: pares (ciclos no loop, peso)."""
    t = np.linspace(0, 1, int(seconds * RATE), endpoint=False)
    x = sum(w * np.sin(2 * np.pi * (c * t + rng.random())) for c, w in parts)
    return (x - x.min()) / (x.max() - x.min())


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / name), "wb") as f:
        f.setnchannels(1)
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())
    print(name, round(x.size / RATE, 2), "s")


L = 10
gust = slow(L, ((1, 1), (3, .7), (4, .4)))
storm = .50 * noise(L, 900, 7000, .3) * (.75 + .25 * slow(L, ((2, 1), (5, .6))))   # chuva
storm += .55 * noise(L, 180, 620, .5) * (.25 + .75 * gust ** 1.5)                   # vento
storm += .16 * noise(L, 560, 760) * gust ** 3                                       # assobio
storm += .60 * noise(L, 40, 260, .6) * slow(L, ((2, 1), (3, .5))) ** 2              # mar batendo
save("Tempestade_Provisorio.wav", storm, .7)

T = 5
t = np.arange(T * RATE) / RATE
rolls = sum(g * np.exp(-((t - c) / w) ** 2) for c, w, g in ((.12, .10, 1), (.55, .25, .8), (1.3, .45, .6), (2.3, .8, .35)))
thunder = noise(T, 25, 190, .5) * rolls + .5 * noise(T, 600, 5000, .2) * np.exp(-t / .09)
thunder *= np.clip(t / .004, 0, 1) * np.clip((T - t) / 1.2, 0, 1)
save("Trovao_Provisorio.wav", np.tanh(2.2 * thunder), .85)

L = 12
wash = slow(L, ((3, 1), (2, .4)))
calm = .6 * noise(L, 120, 900, .5) * (.2 + .8 * wash ** 2) + .25 * noise(L, 900, 4200, .4) * wash ** 4
save("MarCalmo_Provisorio.wav", calm, .35)
