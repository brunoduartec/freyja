"""python3 texturas.py. Texturas do hotel em pixels visíveis (48 px por metro), que se repetem sem emenda.

RGB multiplica a cor da peça e 0,5 é neutro. O alfa é a altura do acabamento: onde ela fica
abaixo do desgaste do material, o shader Hotel248/Cenario mostra a camada de baixo.
"""
from pathlib import Path
import numpy as np
from PIL import Image

dest = Path(__file__).resolve().parents[3] / 'Freyja/Assets/_Project/Resources/Hotel248/Texturas'
dest.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(248)


def noise(n, u, v=None, seed=None):
    """Ruído periódico de 0 a 1, com manchas de u por v pixels."""
    g = np.random.default_rng(seed) if seed is not None else rng
    v = v or u
    fy, fx = np.meshgrid(np.fft.fftfreq(n), np.fft.fftfreq(n), indexing='ij')
    keep = np.exp(-((fx*u)**2+(fy*v)**2)*4)
    a = np.fft.ifft2(np.fft.fft2(g.standard_normal((n, n)))*keep).real
    order = a.ravel().argsort().argsort().reshape(n, n)
    return order/(n*n-1)


def steps(a, n):
    return np.round(a*n)/n


def tint(value, warm):
    """Valor em torno de 0,5 com desvio para o quente (+) ou frio (-)."""
    return np.stack([value*(1+warm), value, value*(1-warm*1.3)], -1)


def save(name, rgb, alpha=None):
    n = rgb.shape[0]
    a = np.ones((n, n)) if alpha is None else alpha
    out = np.concatenate([rgb, a[..., None]], -1)
    Image.fromarray((np.clip(out, 0, 1)*255+.5).astype('uint8'), 'RGBA').save(dest/(name+'.png'), optimize=True)


def edges(mask):
    """Pixels da máscara que encostam no lado de cima e no de baixo da borda."""
    return mask & ~np.roll(mask, 1, 0), mask & ~np.roll(mask, -1, 0)


def plaster():
    n = 256
    stain = noise(n, 60)
    mottle = noise(n, 9)
    grain = noise(n, 1.6)
    drip = noise(n, 3, 70)
    v = .5+.13*(steps(stain, 6)-.5)+.09*(steps(mottle, 5)-.5)+.05*(steps(grain, 3)-.5)
    v -= .085*(drip > .87)
    # Remendos claros e trincas finas.
    patch = noise(n, 26)
    v += .045*(patch > .86)
    # Só onde a parede trabalhou. Sem isto as trincas fecham anéis.
    crack = (np.abs(noise(n, 40)-.5) < .012) & (noise(n, 30) > .74)
    v = np.where(crack, v*.66, v)
    warm = .05*(steps(noise(n, 45), 5)-.35)
    height = .62*noise(n, 30)+.27*noise(n, 8)+.11*noise(n, 2.5)
    height = height.ravel().argsort().argsort().reshape(n, n)/(n*n-1)
    save('Reboco', tint(v, warm), height)


def brick():
    n = 128
    v = np.zeros((n, n))
    warm = np.zeros((n, n))
    for row in range(16):
        for k in range(8):
            y, x = row*8, k*16+(8 if row % 2 else 0)
            tone = rng.choice([.39, .46, .52, .58])
            ys = np.arange(y, y+8) % n
            xs = np.arange(x, x+16) % n
            v[np.ix_(ys, xs)] = tone
            v[np.ix_(ys[:1], xs)] = tone*1.18
            v[np.ix_(ys[6:7], xs)] = tone*.8
            v[np.ix_(ys[7:], xs)] = .67
            v[np.ix_(ys, xs[15:])] = .67
            mortar = -.12
            warm[np.ix_(ys, xs)] = rng.uniform(-.02, .06)
            warm[np.ix_(ys[7:], xs)] = mortar
            warm[np.ix_(ys, xs[15:])] = mortar
    v *= .82+.36*steps(noise(n, 2.2), 4)
    save('Tijolo', tint(v, warm), noise(n, 5))


def wood():
    n = 128
    # O veio corre em U. As ondas se apertam em volta dos nós.
    y = np.arange(n)[:, None]*np.ones((1, n))
    x = np.arange(n)[None, :]*np.ones((n, 1))
    bend = 7*(noise(n, 70, 26)-.5)
    knots = np.zeros((n, n))
    for _ in range(4):
        cx, cy = rng.uniform(0, n, 2)
        dx = (x-cx+n/2) % n-n/2
        dy = (y-cy+n/2) % n-n/2
        r = np.hypot(dx*.42, dy)
        bend += np.sign(dy)*5.5*np.exp(-(r/8)**2)
        knots = np.maximum(knots, np.exp(-(r/2.6)**2))
    rings = .5+.5*np.sin((y+bend)*2*np.pi/8+3*noise(n, 60, 5))
    fiber = noise(n, 26, 1.1)
    v = .5+.15*(steps(rings, 4)-.5)+.17*(steps(fiber, 5)-.5)-.25*steps(knots, 4)
    crack = noise(n, 30, 1.2) > .975
    v = np.where(crack, v*.52, v)
    save('Madeira', tint(v, .07*(steps(noise(n, 40, 6), 4)-.4)), 1-steps(fiber, 8)*.55-.45*crack)


def paint():
    n = 128
    brush = noise(n, 36, 1.3)
    v = .5+.1*(steps(brush, 4)-.5)+.09*(steps(noise(n, 24, 14), 5)-.5)
    v -= .1*(noise(n, 40, 2) > .95)
    flake = .55*noise(n, 16, 5)+.3*noise(n, 5, 2)+.15*noise(n, 1.5)
    flake = flake.ravel().argsort().argsort().reshape(n, n)/(n*n-1)
    save('Pintura', tint(v, .04*(noise(n, 30)-.5)), flake)


def stone():
    n = 128
    v = .5+.17*(steps(noise(n, 22), 6)-.5)+.13*(steps(noise(n, 5), 4)-.5)+.09*(steps(noise(n, 1.5), 3)-.5)
    pit = noise(n, 2.6) > .955
    v = np.where(pit, v*.6, v)
    v = np.where(np.roll(pit, 1, 0) & ~pit, v*1.18, v)
    crack = (np.abs(noise(n, 30)-.5) < .02) & (noise(n, 24) > .7)
    v = np.where(crack, v*.62, v)
    height = .6*noise(n, 18)+.4*noise(n, 4)
    height = height.ravel().argsort().argsort().reshape(n, n)/(n*n-1)
    save('Pedra', tint(v, .06*(steps(noise(n, 30), 4)-.5)), height)


def clay():
    n = 64
    v = .5+.2*(steps(noise(n, 14, 6), 5)-.5)+.14*(steps(noise(n, 2), 3)-.5)
    v = np.where(noise(n, 3) > .93, v*.68, v)
    height = .5*noise(n, 9)+.5*noise(n, 3)
    save('Barro', tint(v, .09*(noise(n, 9)-.5)), height.ravel().argsort().argsort().reshape(n, n)/(n*n-1))


def cloth():
    n = 64
    y, x = np.mgrid[:n, :n]
    weave = np.where((x//1+y//1) % 2, .53, .47)
    weave = weave+np.where(y % 4 == 0, -.03, 0)
    v = weave+.13*(steps(noise(n, 14), 5)-.5)
    save('Tecido', tint(v, .03*(noise(n, 12)-.5)), noise(n, 7))


def leaf():
    n = 64
    v = .5+.3*(steps(noise(n, 9, 3), 4)-.5)+.17*(steps(noise(n, 2), 3)-.5)
    save('Folha', tint(v, .16*(noise(n, 7)-.5)), noise(n, 5))


def metal():
    n = 64
    v = .5+.12*(steps(noise(n, 12, 1.2), 4)-.5)+.12*(steps(noise(n, 9), 4)-.5)
    height = .6*noise(n, 10)+.4*noise(n, 2)
    save('Metal', tint(v, .04*(noise(n, 12)-.5)), height.ravel().argsort().argsort().reshape(n, n)/(n*n-1))


def glaze():
    n = 64
    v = .5+.1*(steps(noise(n, 16), 5)-.5)+.045*(steps(noise(n, 3), 3)-.5)
    crazing = (np.abs(noise(n, 13)-.5) < .035) & (noise(n, 11) > .6)
    v = np.where(crazing, v*.87, v)
    height = .5*noise(n, 12)+.5*noise(n, 2.5)
    save('Louca', tint(v, .05*(noise(n, 12)-.4)), height.ravel().argsort().argsort().reshape(n, n)/(n*n-1))


def scrub():
    """Encosta ao longe: copas, clareiras e pedra. Um pixel cobre cerca de 30 cm."""
    n = 128
    v = np.full((n, n), .36)
    order = [(rng.uniform(0, n), rng.uniform(0, n)) for _ in range(620)]
    y, x = np.mgrid[:n, :n]
    for cx, cy in sorted(order, key=lambda c: c[1]):
        r = rng.uniform(2.4, 5.2)
        dx = (x-cx+n/2) % n-n/2
        dy = (y-cy+n/2) % n-n/2
        d = np.hypot(dx, dy*1.15)
        tone = rng.uniform(.38, .6)
        inside = d < r
        shade = tone*(1.18-.55*steps(np.clip((dy+r)/(2*r), 0, 1), 3))
        v = np.where(inside, shade, v)
    v = v*(.86+.3*steps(noise(n, 26), 5))
    bare = .7*noise(n, 26, 14)+.3*noise(n, 4)
    save('Encosta', tint(v, .1*(noise(n, 20)-.5)), bare.ravel().argsort().argsort().reshape(n, n)/(n*n-1))


for make in (plaster, brick, wood, paint, stone, clay, cloth, leaf, metal, glaze, scrub):
    make()
print(', '.join(f'{p.stem} {p.stat().st_size//1024} KB' for p in sorted(dest.glob('*.png'))))
