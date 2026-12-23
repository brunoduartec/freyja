"""Passos provisórios do Nilo, sintetizados: cinco variações por tipo de chão.

Uso: python3 Source/Audio/passos.py   (depois, na Unity: Freyja/Áudio/Atualizar biblioteca)
Para trocar por gravações, basta usar os mesmos nomes de arquivo em Audio/Passos.
"""
import pathlib
import wave

import numpy as np

RATE = 44100
OUT = pathlib.Path(__file__).resolve().parents[2] / "Freyja/Assets/_Project/Audio/Passos"


def band(noise, low, high):
    """Filtro de banda com bordas suaves, no domínio da frequência."""
    spectrum = np.fft.rfft(noise)
    freq = np.fft.rfftfreq(len(noise), 1 / RATE)
    gain = 1 / (1 + (low / np.maximum(freq, 1)) ** 4) / (1 + (freq / high) ** 4)
    return np.fft.irfft(spectrum * gain, len(noise))


def envelope(n, attack, decay):
    t = np.arange(n) / RATE
    return np.minimum(t / max(attack, 1e-4), 1) * np.exp(-np.maximum(t - attack, 0) / decay)


def burst(rng, n, low, high, attack, decay):
    noise = band(rng.standard_normal(n), low, high)
    return noise / np.abs(noise).max() * envelope(n, attack, decay)


def modes(rng, n, tones):
    """Corpo que ressoa: tábua, laje ou terra batida."""
    t = np.arange(n) / RATE
    total = np.zeros(n)
    for freq, decay, level in tones:
        freq *= rng.uniform(.93, 1.07)
        total += level * np.sin(2 * np.pi * freq * t + rng.uniform(0, .6)) * np.exp(-t / decay)
    return total * np.minimum(t / .0015, 1)


def grains(rng, n, count, low, high, spread, level):
    """Grãos soltos sob a sola: areia, cascalho, folhas."""
    total = np.zeros(n)
    for _ in range(count):
        size = int(RATE * rng.uniform(.003, .011))
        start = int(rng.beta(1.6, 3.2) * spread * RATE)
        if start + size >= n:
            continue
        grain = band(rng.standard_normal(size), low, high) * np.hanning(size)
        total[start:start + size] += grain * rng.uniform(.3, 1) * level
    return total


def madeira(rng, n):
    return (modes(rng, n, [(92, .055, .9), (168, .040, .7), (305, .024, .42), (540, .014, .22)])
            + .30 * burst(rng, n, 250, 2600, .001, .010))


def pedra(rng, n):
    return (.55 * modes(rng, n, [(125, .018, .8), (410, .009, .35)])
            + .62 * burst(rng, n, 700, 4200, .0008, .011)
            + grains(rng, n, 9, 1500, 6000, .10, .10))


def areia(rng, n):
    return (.22 * modes(rng, n, [(78, .030, .8)])
            + .50 * burst(rng, n, 350, 3000, .022, .055)
            + grains(rng, n, 70, 900, 5200, .19, .16))


def terra(rng, n):
    return (.75 * modes(rng, n, [(84, .032, .9), (150, .020, .5)])
            + .42 * burst(rng, n, 180, 1500, .004, .030)
            + grains(rng, n, 14, 700, 3500, .12, .09))


def grama(rng, n):
    return (.30 * modes(rng, n, [(80, .028, .8)])
            + .34 * burst(rng, n, 1100, 5200, .018, .045)
            + grains(rng, n, 46, 1800, 7000, .17, .15))


# Volume médio de cada chão, para nenhum saltar ao trocar de piso.
GROUNDS = {"Madeira": (madeira, .30), "Pedra": (pedra, .26), "Areia": (areia, .20),
           "Terra": (terra, .26), "Grama": (grama, .17)}


def step(recipe, rng):
    """Calcanhar e, logo depois, a ponta do pé, mais leve."""
    n = int(RATE * .32)
    heel = recipe(rng, n)
    toe = recipe(rng, n) * rng.uniform(.38, .52)
    delay = int(RATE * rng.uniform(.055, .080))
    sound = heel.copy()
    sound[delay:] += toe[:n - delay]
    fade = int(RATE * .04)
    sound[-fade:] *= np.linspace(1, 0, fade)
    return sound


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for index, (name, (recipe, loudness)) in enumerate(GROUNDS.items()):
        for take in range(1, 6):
            sound = step(recipe, np.random.default_rng(1000 * index + take))
            head = sound[:int(RATE * .12)]
            sound *= loudness / np.sqrt(np.mean(head ** 2)) * .5
            peak = np.abs(sound).max()
            if peak > .89:
                sound = np.tanh(sound / peak * 1.3) / np.tanh(1.3) * .89
            with wave.open(str(OUT / f"Passo_{name}_{take}.wav"), "wb") as file:
                file.setnchannels(1)
                file.setsampwidth(2)
                file.setframerate(RATE)
                file.writeframes((sound * 32767).astype("<i2").tobytes())
            power = np.abs(np.fft.rfft(sound)) ** 2
            freq = np.fft.rfftfreq(len(sound), 1 / RATE)
            if take == 1:
                print(f"{name:8} pico {np.abs(sound).max():.2f}  rms {np.sqrt(np.mean(sound[:5292] ** 2)):.3f}"
                      f"  centro {np.sum(freq * power) / power.sum():.0f} Hz")


if __name__ == "__main__":
    main()
