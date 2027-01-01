# Grito da possessão ouvido de longe: o mesmo Grito.wav, abafado e com o eco das encostas. Sem gravação de terceiros.
# Uso, na raiz do repositório: python3 Source/Audio/grito_longe.py
import wave
import numpy as np
PASTA = 'Freyja/Assets/_Project/Audio/Eventos/'
with wave.open(PASTA + 'Grito.wav') as w: R = w.getframerate(); x = np.frombuffer(w.readframes(w.getnframes()), '<i2') / 32768
n = len(x) + int(R * 1.6)
S = np.fft.rfft(x, n); f = np.fft.rfftfreq(n, 1 / R)
seco = np.fft.irfft(S / (1 + (f / 1100) ** 4) * (f > 180), n)
som = seco * .55
for atraso, peso in [(.19, .5), (.37, .42), (.62, .3), (.95, .2), (1.35, .12)]:
    k = int(atraso * R); som[k:] += peso * seco[:n - k]
som *= np.interp(np.arange(n) / R, [0, .25, n / R - .8, n / R], [0, 1, 1, 0])
with wave.open(PASTA + 'Grito_Longe.wav', 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(R); w.writeframes((som / abs(som).max() * 24000).astype('<i2').tobytes())
