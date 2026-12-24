"""Música rápida da missão dos caranguejos (spec 243), sintetizada: pizzicato, marimba e caixinha em ré menor.

Uso: python3 Source/Audio/caranguejos.py   (depois, na Unity: Freyja/Áudio/Atualizar biblioteca)
Provisória, em laço. Para trocar por outra faixa, basta usar o mesmo nome de arquivo em Audio/Musica.
"""
import pathlib
import wave

import numpy as np

RATE = 44100
BPM = 158
BEAT = 60 / BPM
OUT = pathlib.Path(__file__).resolve().parents[2] / "Freyja/Assets/_Project/Audio/Musica/Caranguejos_Corrida.wav"

NAMES = {"C": 0, "C#": 1, "D": 2, "Eb": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "Bb": 10, "B": 11}
CHORDS = {
    "Dm": ("D", "A", ("F4", "A4", "D5")), "Gm": ("G", "D", ("G4", "Bb4", "D5")), "A7": ("A", "E", ("G4", "C#5", "E5")),
    "Bb": ("Bb", "F", ("F4", "Bb4", "D5")), "F": ("F", "C", ("F4", "A4", "C5")), "C": ("C", "G", ("E4", "G4", "C5")),
}

# Uma linha por compasso: acorde (ou dois) e melodia em colcheias. "-" prolonga, "." é pausa, "a/b" são duas semicolcheias.
THEME = [
    ("Dm", "D5 . A4 D5 F5 . E5/F5 E5"),
    ("Dm", "D5 . A4 . D5 E5 F5 ."),
    ("Gm", "G5 . D5 G5 Bb5 . A5/Bb5 A5"),
    ("A7", "G5 F5 E5 . C#5 . E5 ."),
    ("Dm", "D5 . A4 D5 F5 . E5/F5 E5"),
    ("Bb", "D5 F5 Bb5 . A5 G5 F5 ."),
    ("Gm A7", "G5 Bb5 A5 G5 E5 G5 F5 E5"),
    ("Dm", "D5 . A5 . D5 . . ."),
]
BRIDGE = [
    ("F", "A5 - C6 A5 F5 - A5 ."),
    ("C", "G5 - Bb5 G5 E5 - G5 ."),
    ("Gm", "D5/Eb5 D5 G5 . Bb5 . G5 ."),
    ("Dm", "F5/G5 F5 A5 . D6 - . ."),
    ("Bb", "D6 C6 Bb5 . F5 . Bb5 ."),
    ("F", "C6 Bb5 A5 . F5 . A5 ."),
    ("A7", "G5/A5 G5 E5 . C#5 . E5 ."),
    ("A7", "A4 C#5 E5 G5 A5 . . ."),
]


def pitch(name):
    note, octave = name[:-1], int(name[-1])
    return 440 * 2 ** ((NAMES[note] - 9 + 12 * (octave - 4)) / 12)


def pluck(freq, seconds, bright, rng):
    """Corda pinçada: harmônicos que somem mais depressa quanto mais agudos."""
    t = np.arange(int(seconds * RATE)) / RATE
    tone = np.zeros_like(t)
    for h in range(1, 10):
        if freq * h > 9000:
            break
        level = np.sin(np.pi * h * .23) / h ** (2.1 - bright)
        tone += level * np.sin(2 * np.pi * freq * h * t * (1 + 1e-4 * h * h)) * np.exp(-t * (4.2 + 2.1 * h))
    click = rng.standard_normal(len(t)) * np.exp(-t / .003) * .05
    return (tone + click) * np.minimum(t / .002, 1)


def marimba(freq, seconds):
    t = np.arange(int(seconds * RATE)) / RATE
    tone = (np.sin(2 * np.pi * freq * t) * np.exp(-t / .19) + .32 * np.sin(2 * np.pi * freq * 3.93 * t) * np.exp(-t / .05)
            + .10 * np.sin(2 * np.pi * freq * 9.2 * t) * np.exp(-t / .018))
    return tone * np.minimum(t / .0015, 1)


def musicbox(freq, seconds):
    t = np.arange(int(seconds * RATE)) / RATE
    tone = (np.sin(2 * np.pi * freq * 2 * t) * np.exp(-t / .34) + .28 * np.sin(2 * np.pi * freq * 5.4 * t) * np.exp(-t / .09))
    return tone * np.minimum(t / .001, 1)


def shaker(rng, accent):
    n = int(.055 * RATE)
    noise = np.diff(rng.standard_normal(n + 1))
    t = np.arange(n) / RATE
    return noise * np.minimum(t / .006, 1) * np.exp(-t / .014) * (.8 if accent else .42)


def block(high):
    t = np.arange(int(.09 * RATE)) / RATE
    return np.sin(2 * np.pi * (1180 if high else 860) * t) * np.exp(-t / .016) * np.minimum(t / .0008, 1)


def compose():
    bars = THEME + BRIDGE + THEME
    total = int(round(len(bars) * 4 * BEAT * RATE))
    mix = np.zeros((total, 2))
    rng = np.random.default_rng(243)

    def put(sound, beat, level, pan=0.):
        # O que passa do fim volta ao começo: o laço não corta a ressonância.
        where = (int(round(beat * BEAT * RATE)) + np.arange(len(sound))) % total
        angle = (pan + 1) * np.pi / 4
        np.add.at(mix, (where, 0), sound * level * np.cos(angle))
        np.add.at(mix, (where, 1), sound * level * np.sin(angle))

    for index, (chords, melody) in enumerate(bars):
        start = index * 4
        bridge, last = 8 <= index < 16, index >= 16
        names = chords.split()
        for beat in range(4):
            root, fifth, voicing = CHORDS[names[beat * len(names) // 4]]
            low = root if beat % 2 == 0 or len(names) > 1 else fifth
            octave = 2 if NAMES[low] >= 7 else 3
            put(pluck(pitch(f"{low}{octave}"), .55, .35, rng), start + beat, .62)
            for voice, note in enumerate(voicing):
                put(pluck(pitch(note), .22, .75, rng), start + beat + .5, .15, -.35 + .2 * voice)
        for step in range(8):
            put(shaker(rng, step % 2 == 1), start + step * .5, .16, .45)
        put(block(False), start + 1.5, .12, -.5)
        put(block(True), start + 3.5, .12, -.5)

        cells = melody.split()
        for step, cell in enumerate(cells):
            if cell in ".-":
                continue
            held = 1
            while step + held < 8 and cells[step + held] == "-":
                held += 1
            notes = cell.split("/")
            for part, note in enumerate(notes):
                beat = start + step * .5 + part * .5 / len(notes)
                put(marimba(pitch(note), .30 + .16 * held), beat, .40 if not bridge else .24, .12)
                if bridge or last:
                    put(musicbox(pitch(note), .8), beat, .15 if bridge else .09, .3)

    mix = np.tanh(mix * .95)
    return mix / np.abs(mix).max() * .82


def main():
    mix = compose()
    OUT.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT), "wb") as file:
        file.setnchannels(2)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((mix * 32767).astype("<i2").tobytes())
    seam = np.abs(mix[0] - mix[-1]).max()
    print(f"{OUT.name}: {len(mix) / RATE:.2f} s, pico {np.abs(mix).max():.2f}, RMS {np.sqrt((mix ** 2).mean()):.3f}, emenda {seam:.4f}")


if __name__ == "__main__":
    main()
