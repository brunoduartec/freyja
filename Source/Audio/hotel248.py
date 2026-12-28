"""Efeitos originais do prólogo. Execute com Python 3, sem dependências."""
import math, random, struct, wave
from pathlib import Path

folder = Path(__file__).resolve().parents[2]/'Freyja/Assets/_Project/Resources/Hotel248'
rng = random.Random(248)
rate = 24000

def render(name, seconds, fn):
    values = []
    low = 0
    for i in range(int(seconds * rate)):
        t = i/rate
        hiss = rng.uniform(-1, 1)
        low = .86 * low + .14 * hiss
        v = fn(t, hiss, low) * min(t*1100, 1, (seconds-t)*36)
        values.append(math.tanh(v))
    peak = max(map(abs, values))
    with wave.open(str(folder/(name+'.wav')), 'wb') as out:
        out.setparams((1, 2, rate, 0, 'NONE', ''))
        out.writeframes(b''.join(struct.pack('<h', int(v*26700/peak)) for v in values))

def tone(freq, time):
    return math.sin(math.tau * freq * time)

decay = math.exp
render('Batida', .32, lambda t,n,l: (.75*tone(132,t)+.3*tone(264,t)+.18*tone(474,t))*decay(-22*t)+n*decay(-122*t))
render('Passo', .23, lambda t,n,l: (tone(76,t)+l*4)*decay(-30*t)+n*.21*decay(-17*t))
render('Disparo', .81, lambda t,n,l: n*2*decay(-30*t)+l*7*decay(-8*t)+tone(132-220*t,t)*decay(-24*t)+n*.3*decay(-22*abs(t-.18)))
render('Impacto', .83, lambda t,n,l: (n+3*l)*decay(-12*t)+(.31*tone(831,t)+.42*tone(1102,t)+.2*tone(2310,t))*decay(-7*t))
render('Arranque', 2.62, lambda t,n,l: (.26+abs(tone(7,t)))*(.56*tone(51+9*t,t)+.3*tone(101+18*t,t)+l)*min(1,8*t)*decay(-6*max(0,t-1.79)))
