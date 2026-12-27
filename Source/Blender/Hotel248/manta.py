"""python3 manta.py. Solta a manta sobre Nilo deitado e grava manta.npy, lida por hotel.py.

corpo_deitado.npy é o relevo do corpo medido no jogo: células de 2 cm a partir de (-4,2, -0,6), altura em passos de
5 mm, zero onde não há corpo. Se a pose na cama mudar (HotelEscape.Wake), medir de novo, senão o corpo fura o pano.
"""
from pathlib import Path
import numpy as np

src = Path(__file__).resolve().parent
CELL, X0, Z0 = .02, -4.2, -.6
TOP, HALF, FOOT, FLOOR = .53, .496, -2.092, .012
SKIN, ROUND = .02, .07
STEP, LONG, WIDE = .034, 1.53, 1.94

body = np.load(src/'corpo_deitado.npy')*.005
for _ in range(2):
    pad = np.pad(body, 1, mode='edge')
    body = np.max([pad[1+i:pad.shape[0]-1+i, 1+j:pad.shape[1]-1+j] for i in (-1, 0, 1) for j in (-1, 0, 1)
                   if abs(i)+abs(j) < 2], axis=0)
body = np.maximum(body, TOP)

rows, cols = round(LONG/STEP)+1, round(WIDE/STEP)+1
rng = np.random.default_rng(248)
u, v = np.meshgrid(np.arange(rows)*STEP, (np.arange(cols)-(cols-1)/2)*STEP, indexing='ij')
# Um pouco torta e com pano sobrando: quem se cobriu com pressa não esticou a manta.
turn = np.radians(1.8)
p = np.stack([-3.46+.945*(u*np.cos(turn)-v*np.sin(turn)), np.full(u.shape, .93),
              -0.01+.93*(u*np.sin(turn)+v*np.cos(turn))], -1)
p[..., 1] += .02*np.sin(u*13+v*3)+.018*np.sin(v*15-u*5)+rng.normal(0, .003, u.shape)
last = p.copy()

links = []
for du, dv, stiff in ((1, 0, 1), (0, 1, 1), (1, 1, .55), (1, -1, .55), (2, 0, .10), (0, 2, .10)):
    i, j = np.meshgrid(np.arange(rows-du), np.arange(max(0, -dv), cols-max(0, dv)), indexing='ij')
    group = (i//max(1, du) % 2) if du else (j//max(1, dv) % 2)
    if du == 1 and dv:
        group = i % 2
    for k in (0, 1):
        a = i[group == k], j[group == k]
        links.append((a, (a[0]+du, a[1]+dv), STEP*np.hypot(du, dv), stiff))


def height(x, z):
    fx = np.clip((x-X0)/CELL-.5, 0, body.shape[0]-1.001)
    fz = np.clip((z-Z0)/CELL-.5, 0, body.shape[1]-1.001)
    i, k = fx.astype(int), fz.astype(int)
    a, b = fx-i, fz-k
    return (body[i, k]*(1-a)+body[i+1, k]*a)*(1-b)+(body[i, k+1]*(1-a)+body[i+1, k+1]*a)*b


def collide(p, before):
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    # Os pés da cama passam rente à cabeceira do colchão: a barra para antes deles.
    x[...] = np.minimum(x, np.maximum(before[..., 0], FOOT))
    # A travessa de ferro fica 5 cm para fora do colchão, a 35 cm do chão.
    wall = HALF+SKIN+.05*np.clip((.45-y)/.06, 0, 1)
    side = wall-np.abs(z)
    # Beirada do colchão arredondada.
    edge = np.clip(np.abs(z)-(HALF+SKIN-ROUND), 0, ROUND)
    ground = height(x, z)+SKIN-(ROUND-np.sqrt(ROUND**2-edge**2))
    over = side > 0
    deep = ground-y
    # Encostada na lateral do colchão, a manta escorrega para fora. Em cima, sobe.
    out = over & (deep > side) & (y < TOP)
    up = over & ~out & (deep > 0)
    z[out] = np.sign(z[out])*wall[out]
    y[up] = ground[up]
    low = y < FLOOR
    y[low] = FLOOR
    touch = (up | out | low)[..., None]
    slide = p-before
    slide[..., 1] = 0
    # Lã sobre lã: parada, não desliza com puxão pequeno.
    still = np.linalg.norm(slide, axis=-1, keepdims=True) < .004
    grip = np.where(up[..., None], np.where(still, 1, .8), .3)
    p -= np.where(touch, slide*grip, 0)


dt, SETTLE = 1/90, 130
for step in range(400):
    calm = .985 if step < 260 else .93
    speed = (p-last)*calm
    last = p.copy()
    p = p+speed
    # Primeiro o pano assenta em volta do corpo, com as laterais seguras no alto. Depois elas caem.
    beyond = np.abs(p[..., 2]) > HALF-.03
    if step < SETTLE:
        p[..., 1] -= np.where(beyond, 0, 9.8*2.4*dt*dt)
        p[..., 2] += np.where(beyond, np.sign(p[..., 2])*2.5*dt*dt, 0)
    else:
        p[..., 1] -= 9.8*dt*dt
    for _ in range(12):
        for a, b, rest, stiff in links:
            d = p[b]-p[a]
            length = np.linalg.norm(d, axis=1, keepdims=True)
            pull = d*(stiff*.5*(1-rest/np.maximum(length, 1e-6)))
            p[a] += pull
            p[b] -= pull
    collide(p, last)
    if step < SETTLE:
        p[beyond, 1] = np.maximum(p[beyond, 1], TOP+.1)

# Tira o serrilhado da malha sem apagar as dobras.
for _ in range(2):
    q = np.pad(p, ((1, 1), (1, 1), (0, 0)), mode='reflect', reflect_type='odd')
    p = .5*p+.125*(q[:-2, 1:-1]+q[2:, 1:-1]+q[1:-1, :-2]+q[1:-1, 2:])
up = np.abs(p[..., 2]) < HALF-ROUND
p[up, 1] = np.maximum(p[up, 1], height(p[up, 0], p[up, 2])+.014)
np.save(src/'manta.npy', p.astype(np.float32))
gap = p[..., 1]-height(p[..., 0], p[..., 2])
inside = np.abs(p[..., 2]) < HALF
print('malha', p.shape, 'x', p[..., 0].min().round(3), p[..., 0].max().round(3), 'z', p[..., 2].min().round(3),
      p[..., 2].max().round(3), 'y', p[..., 1].min().round(3), p[..., 1].max().round(3))
print('folga mínima sobre o corpo', gap[inside].min().round(4), 'movimento final', np.abs(p-last).max().round(5))
print('barra dos pés', p[-1, :, 0].min().round(3), 'peito', p[0, :, 0].min().round(3), p[0, :, 0].max().round(3))
