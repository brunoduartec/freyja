# Sintetiza o grito da possessão (nenhuma gravação de terceiros). Uso: python grito.py saida.wav
import sys, wave
import numpy as np
R = 44100; n = int(R * 2.9); t = np.arange(n) / R; g = np.random.default_rng(7)
def smooth(x, k): return np.convolve(x, np.ones(k) / k, 'same')
f0 = np.interp(t, [0, .18, .7, 1.7, 2.5, 2.9], [300, 610, 680, 590, 430, 260])
f0 = f0 * (1 + .03 * np.sin(2 * np.pi * 6.3 * t) + .05 * smooth(g.standard_normal(n), 500) * 22)
def voice(f):
    p = np.cumsum(f) / R
    return 2 * (p % 1) - 1
# duas vozes ao mesmo tempo: a da pessoa e outra, mais grave
src = voice(f0) + .55 * voice(f0 * .5) + .5 * voice(f0 * .371) + .55 * g.standard_normal(n)
S = np.fft.rfft(src); f = np.fft.rfftfreq(n, 1 / R)
form = sum(a / (1 + ((f - c) / b) ** 2) for c, b, a in [(850, 130, 1), (1450, 170, .8), (2700, 260, .9), (3600, 380, .5)])
x = np.fft.irfft(S * form, n); x /= abs(x).max()
x = np.tanh(x * 5) * np.interp(t, [0, .06, .5, 1.9, 2.9], [0, .9, 1, .8, 0]) * (1 + .3 * np.sin(2 * np.pi * 37 * t))
out = np.concatenate([x, np.zeros(int(R * 1.1))])
for d, a in [(.11, .4), (.23, .3), (.41, .2), (.67, .13)]:
    k = int(d * R); out[k:k + n] += a * x[:len(out) - k]
out = (out / abs(out).max() * 30000).astype('<i2')
with wave.open(sys.argv[1], 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes(out.tobytes())
