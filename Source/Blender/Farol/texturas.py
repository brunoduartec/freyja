"""Texturas em pixels do farol, 64 x 64: cobre oxidado do telhado, pedra e reboco de baixo contraste (a cor vem do material)."""
from pathlib import Path
from random import Random
from PIL import Image
r = Random(8); N = 64; im = Image.new("RGB", (N,N)); px = im.load()
verdes = [(103,143,124),(111,151,131),(95,134,117),(119,158,137),(100,139,126)]
for y in range(0,N,2):
    for x in range(0,N,4):
        c = r.choice(verdes)
        for j in range(2):
            for i in range(4): px[x+i,y+j] = tuple(v+r.randint(-3,3) for v in c)
for _ in range(13):                      # placas em degraus com um fio escorrendo
    x, y, w, h = r.randrange(N), r.randrange(N), r.randint(3,8), r.randint(2,5); cor = r.choice([(139,98,72),(152,110,80),(126,92,74)])
    for j in range(h):
        a = r.randint(-1,1)
        for i in range(w+a): px[(x+i)%N,(y+j)%N] = tuple(v+r.randint(-5,5) for v in cor)
    for j in range(r.randint(3,11)): px[(x+w//2)%N,(y+h+j)%N] = tuple((a+b)//2 for a, b in zip(cor, verdes[0]))
DEST = Path(__file__).resolve().parents[3]/"Freyja/Assets/_Project/Art/Environment/Farol/Texturas"
im.save(DEST/"cobre_oxidado_64.png")


def manchas(nome, semente, camadas, base):
    """Soma de retângulos em degraus que repetem sem emenda: (quantos, largura, altura, amplitude)."""
    r = Random(semente); g = [[0.]*N for _ in range(N)]
    for quantos, (l0,l1), (a0,a1), amp in camadas:
        for _ in range(quantos):
            x, y, w, h, v = r.randrange(N), r.randrange(N), r.randint(l0,l1), r.randint(a0,a1), r.choice((-1,1))*amp*r.uniform(.6,1)
            for j in range(h):
                recuo = r.randint(0,2)
                for i in range(recuo, w-r.randint(0,2)): g[(y+j)%N][(x+i)%N] = .5*g[(y+j)%N][(x+i)%N]+v
    im = Image.new("RGB", (N,N))
    im.putdata([tuple(round(max(0,min(1,c*(1+v)))*255) for c in base) for linha in g for v in linha]); im.save(DEST/nome)


manchas("pedra_farol_64.png", 21, [(26,(12,26),(8,18),.05),(90,(5,12),(3,8),.045),(260,(2,5),(1,3),.05)], (.66,.65,.66))
manchas("reboco_farol_64.png", 5, [(22,(10,22),(6,14),.022),(70,(4,10),(2,6),.022),(60,(2,4),(1,2),.03)], (.86,.85,.84))
