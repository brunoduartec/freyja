"""Texturas do túnel rústico 183 (32–64 px, filtro de ponto no Unity). Uso, na raiz: python3 Source/Blender/Tunel183Rustico/texturas.py
Ajustes aprovados após o protótipo: madeira mais clara e quente que a rocha (contraste), rocha um pouco mais fria,
placa grande e legível e chama do lampião. As texturas de terra, ferrugem e teia ficam como estão.
"""
import os, random
from PIL import Image, ImageDraw, ImageFont

OUT = "Freyja/Assets/_Project/Art/Environment/Tunel183Rustico/Texturas"
R = random.Random(183)


def clamp(c): return tuple(max(0, min(255, int(v))) for v in c)


def wood():
    """Madeira velha de escora: veios verticais castanho-alaranjados, nós escuros e manchas de podre."""
    im = Image.new("RGB", (32, 32)); px = im.load()
    for x in range(32):
        band = R.uniform(-14, 14)
        for y in range(32):
            n = R.uniform(-9, 9) + band + (10 if (x + y // 7) % 6 == 0 else 0)
            px[x, y] = clamp((112 + n, 74 + n * .8, 42 + n * .5))
    d = ImageDraw.Draw(im)
    for _ in range(3):
        x, y = R.randrange(2, 29), R.randrange(2, 29); d.ellipse((x - 1, y - 2, x + 2, y + 2), fill=(58, 36, 20))
    for _ in range(4):
        x, y = R.randrange(0, 30), R.randrange(0, 28); d.rectangle((x, y, x + 2, y + R.randrange(3, 7)), fill=(70, 52, 34))
    im.save(f"{OUT}/madeira_podre_32.png")


def rock():
    """Rocha um pouco mais fria e escura, para a madeira se destacar."""
    im = Image.open(f"{OUT}/rocha_mina_64.png").convert("RGB"); px = im.load()
    if sum(px[x, y][0] for x in range(64) for y in range(64)) / 4096 < 78: return  # já esfriada (rodar de novo não escurece)
    for x in range(64):
        for y in range(64):
            r, g, b = px[x, y]; px[x, y] = clamp((r * .84, g * .87, b * .93))
    im.save(f"{OUT}/rocha_mina_64.png")


def sign():
    """Placa grande da mineração, pintada à mão e gasta: diz para onde vai cada lado da galeria."""
    W, H = 128, 64
    im = Image.new("RGB", (W, H)); px = im.load()
    for y in range(H):
        plank = (y // 16) * 9
        for x in range(W):
            n = R.uniform(-7, 7) + plank
            px[x, y] = clamp((128 + n, 92 + n * .8, 56 + n * .5))
    d = ImageDraw.Draw(im)
    for y in (15, 31, 47): d.line((0, y, W, y), fill=(60, 40, 24))
    font = ImageFont.load_default(size=13)
    paint = (232, 222, 196)
    mask = Image.new("L", (W, H)); md = ImageDraw.Draw(mask)
    md.text((W // 2, 13), "MINA", font=ImageFont.load_default(size=17), anchor="mm", fill=255)
    md.text((W // 2, 34), "GALERIA DO MAR", font=font, anchor="mm", fill=255)
    md.text((6, 52), "< RUINA", font=font, anchor="lm", fill=255); md.text((W - 6, 52), "ILHOTA >", font=font, anchor="rm", fill=255)
    mask = mask.point(lambda v: 255 if v > 110 else 0)  # letras sem suavização, pixels visíveis
    ink = Image.new("RGB", (W, H), paint)
    for _ in range(140):  # tinta descascada
        x, y = R.randrange(W), R.randrange(H); mask.putpixel((x, y), 0)
    im.paste(ink, (0, 0), mask)
    for x, y in ((3, 3), (W - 4, 3), (3, H - 4), (W - 4, H - 4)): d.rectangle((x - 1, y - 1, x + 1, y + 1), fill=(40, 30, 24))
    im.save(f"{OUT}/placa_mina_128.png")


def flame():
    im = Image.new("RGB", (8, 8), (255, 190, 90)); im.putpixel((3, 3), (255, 240, 180)); im.putpixel((4, 4), (255, 240, 180))
    im.save(f"{OUT}/chama_8.png")


wood(); rock(); sign(); flame()
print("texturas ok")
