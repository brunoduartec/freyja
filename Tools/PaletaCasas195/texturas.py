"""Spec 195: texturas 64 px das variantes de reboco, barra e madeira (determinísticas)."""
import random, sys
from pathlib import Path
from PIL import Image

OUT = Path(__file__).resolve().parents[2] / "Freyja/Assets/_Project/Art/Environment/PaletaCasas195/Texturas"
S = 64

def jitter(c, rng, a=3):
    return tuple(max(0, min(255, v + rng.randint(-a, a))) for v in c)

def flat(name, color, seed, noise=3):
    rng = random.Random(seed); im = Image.new("RGB", (S, S))
    im.putdata([jitter(color, rng, noise) for _ in range(S * S)])
    return name, im

def blotchy(name, base, blot, seed, count, rmax):
    rng = random.Random(seed); _, im = flat(name, base, seed)
    px = im.load()
    for _ in range(count):
        cx, cy, r = rng.randrange(S), rng.randrange(S), rng.randint(3, rmax)
        for y in range(cy - r, cy + r + 1):
            for x in range(cx - r, cx + r + 1):
                if (x - cx) ** 2 + (y - cy) ** 2 <= r * r * rng.uniform(.6, 1.0):
                    px[x % S, y % S] = jitter(blot, rng, 4)
    return name, im

def pedra(seed):
    rng = random.Random(seed); im = Image.new("RGB", (S, S)); px = im.load()
    mortar = (184, 174, 152); tones = [(150, 140, 122), (166, 154, 134), (136, 127, 112), (158, 146, 124)]
    rows = [0, 11, 21, 32, 43, 53, 64]
    for i in range(len(rows) - 1):
        y0, y1, x = rows[i], rows[i + 1], (i * 9) % 16
        cuts = [x]
        while cuts[-1] < x + S:
            cuts.append(cuts[-1] + rng.randint(12, 20))
        for a, b in zip(cuts, cuts[1:]):
            tone = rng.choice(tones)
            for yy in range(y0, y1):
                for xx in range(a, b):
                    edge = yy == y0 or xx == a
                    px[xx % S, yy] = jitter(mortar if edge else tone, rng, 2 if edge else 5)
    return "reboco_pedra_aparente", im

TEX = [
    flat("reboco_caiado", (232, 228, 214), 1),
    flat("reboco_ocre", (214, 170, 96), 2),
    flat("reboco_rosa_palido", (222, 180, 162), 3),
    flat("reboco_terracota_clara", (200, 130, 94), 4),
    flat("reboco_creme_esverdeado", (204, 199, 160), 5),
    blotchy("reboco_creme_manchado", (213, 192, 157), (190, 168, 130), 6, 14, 6),
    blotchy("reboco_creme_gasto", (205, 186, 152), (176, 166, 146), 7, 22, 4),
    pedra(8),
    flat("barra_azul", (96, 138, 168), 9),
    flat("madeira_vermelho_oxido", (138, 62, 44), 10, 4),
]

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for name, im in TEX:
        im.save(OUT / f"{name}.png")
    print(len(TEX), "texturas em", OUT, file=sys.stderr)
