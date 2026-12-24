"""Sons dos desafios da campanha (spec 243), todos sintetizados, sem gravação de terceiros.

Uso: python3 Source/Audio/missoes.py   (depois, na Unity: Freyja/Áudio/Atualizar biblioteca)
"""
import pathlib
import wave

import numpy as np

RATE = 44100
OUT = pathlib.Path(__file__).resolve().parents[2] / "Freyja/Assets/_Project/Audio/Eventos"
rng = np.random.default_rng(243)


def time(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def noise(n):
    return rng.standard_normal(n)


def band(x, low, high):
    """Filtro passa-faixa por Fourier, com bordas suaves."""
    spectrum = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    shape = 1 / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4)
    return np.fft.irfft(spectrum * shape, len(x))


def ring(t, partials, decay):
    """Corpo que ressoa: cada parcial é (frequência, nível, quanto o tempo dela encurta)."""
    return sum(level * np.sin(2 * np.pi * f * t + f) * np.exp(-t * decay * fast) for f, level, fast in partials)


def place(total, *parts):
    out = np.zeros(int(total * RATE))
    for at, sound in parts:
        i = int(at * RATE)
        n = min(len(sound), len(out) - i)
        out[i:i + n] += sound[:n]
    return out


def echo(x, gap, amount, times=3):
    out = np.concatenate([x, np.zeros(int(gap * times * RATE))])
    for k in range(1, times + 1):
        i = int(gap * k * RATE)
        out[i:i + len(x)] += x * amount ** k
    return out


def save(name, x, peak=.8):
    x = np.asarray(x, float)
    edge = min(200, len(x) // 4)
    x[:20] *= np.linspace(0, 1, 20)
    x[-edge:] *= np.linspace(1, 0, edge)
    x = x / np.max(np.abs(x)) * peak
    with wave.open(str(OUT / (name + ".wav")), "wb") as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(RATE)
        f.writeframes((x * 32767).astype("<i2").tobytes())


def bell(midi, seconds=1.4, soft=1.0):
    f = 440 * 2 ** ((midi - 69) / 12)
    t = time(seconds)
    return ring(t, [(f, 1, 1), (f * 2, .35, 1.6), (f * 3.01, .16 * soft, 2.6), (f * 5.4, .06 * soft, 5)], 3.2) * np.minimum(t / .003, 1)


def marimba(midi, seconds=.7):
    f = 440 * 2 ** ((midi - 69) / 12)
    t = time(seconds)
    return ring(t, [(f, 1, 1), (f * 3.93, .3, 3.4), (f * 9.1, .07, 8)], 7) * np.minimum(t / .002, 1)


def thud(freq, seconds=.35, grit=.5):
    t = time(seconds)
    body = np.sin(2 * np.pi * freq * t * (1 + .6 * np.exp(-t * 40))) * np.exp(-t * 16)
    return body + grit * band(noise(len(t)), 200, 2600) * np.exp(-t * 45)


def clang(base, seconds=1.1, decay=5.0):
    t = time(seconds)
    parts = [(base * r, 1 / (k + 1) ** .7, 1 + k * .5) for k, r in enumerate((1, 1.49, 2.13, 2.76, 3.61, 4.93, 6.2))]
    return ring(t, parts, decay) + .5 * band(noise(len(t)), 900, 7000) * np.exp(-t * 60)


# Vitória: arpejo que sobe e pousa num acorde aberto. Mesma tonalidade da corrida dos caranguejos.
save("Vitoria", echo(place(2.0, *[(i * .085, .8 * marimba(m)) for i, m in enumerate((62, 66, 69, 74))],
    (.36, bell(74, 1.6)), (.36, .7 * bell(78, 1.6)), (.36, .6 * bell(81, 1.6)), (.5, .4 * bell(86, 1.4))), .16, .28, 2), .75)
save("Etapa", echo(place(.8, (0, marimba(69)), (.1, marimba(74)), (.1, .3 * bell(81, .6))), .12, .22, 2), .6)
save("Alavanca", place(.6, (0, .5 * thud(140, .2)), (.09, clang(330, .4, 14)), (.1, thud(90, .4))), .75)
for n, f in ((1, 210), (2, 170), (3, 240)):
    t = time(.5)
    crack = sum(np.roll(band(noise(len(t)), 500, 5200) * np.exp(-t * 70), int(d * RATE)) * a for d, a in ((0, 1), (.035 + .01 * n, .7), (.09, .45)))
    save(f"Tabua_Estalo_{n}", crack + .8 * thud(f, .5, .2), .8)

t = time(3.6)
speed = np.clip(t / .7, 0, 1)
rumble = band(noise(len(t)), 45, 260) * 1.4 + band(noise(len(t)), 700, 2600) * .22
clicks = np.zeros(len(t))
at = .12
while at < 3.3:
    i = int(at * RATE)
    c = thud(150, .12, 1.2) * .9
    clicks[i:i + len(c)] += c[:len(clicks) - i]
    at += .34 - .13 * min(at / 1.2, 1)
squeal = np.sin(2 * np.pi * (1380 + 40 * np.sin(2 * np.pi * 5 * t)) * t) * np.exp(-((t - 1.5) / .4) ** 2) * .07
save("Vagonete_Rolar", (rumble * speed + clicks + squeal) * np.clip((3.6 - t) / .5, 0, 1), .8)
save("Vagonete_Bater", place(1.5, (0, 1.3 * thud(62, .6, .8)), (0, clang(196, 1.4, 4)), (.16, .4 * clang(262, .8, 7)), (.31, .3 * thud(80, .4))), .9)

save("Pedra_Encaixe", place(.6, (0, thud(118, .35, 1.4)), (.05, .5 * thud(170, .2, 1.8)), (.06, .3 * band(noise(int(.3 * RATE)), 1500, 6000) * np.exp(-time(.3) * 16))), .85)
save("Pedra_Solta", place(.5, (0, .6 * thud(190, .2, 2)), (.12, .4 * thud(230, .15, 2)), (.2, .25 * thud(260, .1, 2))), .6)
save("Manivela", place(1.3, *[(.02 + i * .085, (.6 + .4 * (i % 3 == 0)) * clang(520 + 25 * (i % 4), .12, 34)) for i in range(13)],
    (0, .35 * band(noise(int(1.25 * RATE)), 260, 900) * np.sin(np.pi * time(1.25) / 1.25))), .7)

t = time(3.4)
flow = band(noise(len(t)), 250, 3400) * (1 + .35 * np.sin(2 * np.pi * 2.3 * t) * np.sin(2 * np.pi * 3.7 * t)) + band(noise(len(t)), 60, 240)
bubbles = np.zeros(len(t))
for _ in range(70):
    s = time(.07)
    f0 = rng.uniform(380, 1100)
    b = np.sin(2 * np.pi * f0 * s * (1 + 5 * s)) * np.exp(-s * 45)
    i = rng.integers(0, len(t) - len(b))
    bubbles[i:i + len(b)] += b * rng.uniform(.4, 1.4)
save("Agua_Correr", (flow + bubbles) * np.minimum(t / .35, 1) * np.clip((3.4 - t) / 1.4, 0, 1), .7)

t = time(.9)
puff = band(noise(len(t)), 150, 1700) * np.exp(-((t - .13) / .1) ** 2) * 1.5 + band(noise(len(t)), 90, 420) * np.exp(-t * 4) * .5
save("Lampiao_Acender", puff + place(.9, (0, .5 * band(noise(int(.08 * RATE)), 2500, 9000)), (.16, .35 * bell(83, .7))), .7)
t = time(2.6)
gust = band(noise(len(t)), 220, 900) * (1 + .4 * np.sin(2 * np.pi * 1.7 * t)) + .5 * band(noise(len(t)), 900, 2600) * np.sin(np.pi * np.clip(t / 2.2, 0, 1)) ** 2
save("Vento_Rajada", gust * np.sin(np.pi * np.clip(t / 2.6, 0, 1)) ** 1.5, .6)
save("Foto_Revelar", echo(place(1.7, *[(i * .05, (.5 - .03 * i) * bell(m, 1.2, .4)) for i, m in enumerate((74, 78, 81, 85, 86, 90))]), .2, .35, 3), .55)

t = time(.8)
scurry = sum(np.roll(band(noise(len(t)), 1200, 6500) * np.exp(-t * 90), int((.04 + .055 * k) * RATE)) * (1 - k / 14) for k in range(12))
save("Lagarto_Fuga", scurry + .3 * place(.8, (0, .4 * np.sin(2 * np.pi * (1900 - 900 * time(.12) / .12) * time(.12)))), .6)

t = time(.34)
chirp = np.sin(2 * np.pi * np.cumsum(np.where(t < .12, 1500 + 5200 * t, 2300 - 1500 * (t - .16))) / RATE)
save("Lagarto_Alerta", chirp * (np.exp(-((t - .06) / .035) ** 2) + .8 * np.exp(-((t - .20) / .05) ** 2)), .45)

t = time(.9)
save("Remada", band(noise(len(t)), 300, 2600) * np.exp(-((t - .22) / .16) ** 2) + .5 * band(noise(len(t)), 900, 4200) * np.exp(-((t - .55) / .14) ** 2), .5)
save("Barco_Bater", place(.9, (0, 1.2 * thud(74, .5, .7)), (.07, .6 * thud(128, .3, .6)), (.05, .3 * band(noise(int(.7 * RATE)), 300, 2400) * np.exp(-time(.7) * 7))), .85)


def voice(notes, seconds):
    """Voz sem palavras ao longe: fonte glotal passada por dois formantes, com eco de largo."""
    t = time(seconds)
    f = np.interp(t, *zip(*notes))
    phase = 2 * np.pi * np.cumsum(f * (1 + .012 * np.sin(2 * np.pi * 5.2 * t))) / RATE
    source = sum(np.sin(phase * h) / h for h in range(1, 22))
    syllables = np.clip(np.sin(np.pi * t * 2.6) ** 2 * 1.5, 0, 1) * np.minimum(t / .05, 1)
    return echo((band(source, 380, 620) + .5 * band(source, 850, 1150)) * syllables, .23, .42, 4)


for n, notes in enumerate((((0, 122), (.4, 138), (1.1, 116), (1.5, 104)), ((0, 112), (.5, 130), (1, 142), (1.5, 110)), ((0, 134), (.6, 118), (1.5, 98))), 1):
    save(f"Voz_Longe_{n}", voice(notes, 1.5), .6)
print("ok", len(list(OUT.glob("*.wav"))))
