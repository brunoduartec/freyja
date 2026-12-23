"""Texturas em pixels do mirante, neutras: 0,5 mantém a cor do vértice (o shader multiplica por 2). 32 px por metro.

python3 Source/Blender/Mirante/texturas.py
"""
from pathlib import Path
import numpy as np
from PIL import Image

DEST = Path(__file__).resolve().parents[3] / "Freyja/Assets/_Project/Art/Environment/Mirante/Texturas"
DEST.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(235)


def ruido(h, w, ch, cw):                # blocos ch x cw que repetem sem emenda
    a = rng.random((h//ch, w//cw))
    return np.kron(a, np.ones((ch, cw)))


def salvar(nome, a, tons, amplitude):
    a = (a.argsort(axis=None).argsort().reshape(a.shape)+.5)/a.size      # histograma uniforme
    a = np.floor(a*tons)/(tons-1)
    v = .5+(a-.5)*amplitude
    v *= .5/v.mean()
    Image.fromarray((np.clip(v,0,1)*255).round().astype(np.uint8)).convert("RGB").save(DEST/f"{nome}.png")
    print(nome, a.shape, round(float(v.min()),2), round(float(v.max()),2))


salvar("Mirante_Pedra", ruido(128,128,8,8)*.15+ruido(128,128,4,4)*.35+ruido(128,128,2,2)*.6+ruido(128,128,1,1)*.25, 6, .13)
salvar("Mirante_Madeira", ruido(64,128,2,32)*.5+ruido(64,128,1,16)*.55+ruido(64,128,1,4)*.35, 6, .42)
salvar("Mirante_Metal", ruido(64,64,8,8)*.6+ruido(64,64,2,4)*.4+ruido(64,64,1,1)*.12, 5, .20)
salvar("Mirante_Folha", ruido(32,32,2,2)*.6+ruido(32,32,1,1)*.4, 4, .26)
