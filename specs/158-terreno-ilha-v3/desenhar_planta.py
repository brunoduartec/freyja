import json, math
pts = json.load(open('/tmp/mapa/terreno.json'))
S = 7  # px por metro
X0, X1, Z0, Z1 = -62, 62, -66, 108
W, H = (X1 - X0) * S, (Z1 - Z0) * S + 90
def px(x): return (x - X0) * S
def pz(z): return (Z1 - z) * S
out = []
a = out.append
a(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="Helvetica, Arial, sans-serif">')
a(f'<rect width="{W}" height="{H}" fill="#9fd3d6"/>')

def cor(y):
    if y < 2: return '#e9dcb4'
    if y < 6: return '#cfdca6'
    if y < 10: return '#b9d094'
    if y < 14: return '#a5c283'
    if y < 18: return '#91b273'
    return '#7fa264'
grid={(x,z):y for x,z,y in pts}
for _ in range(2):
    add={}
    for x in range(-55,55,5):
        for z in range(-55,55,5):
            if (x,z) in grid: continue
            n=[grid[k] for k in ((x+5,z),(x-5,z),(x,z+5),(x,z-5)) if k in grid]
            if len(n)>=3: add[(x,z)]=sum(n)/len(n)
    grid.update(add)
for (x, z), y in grid.items():
    if y < 0.9: continue
    a(f'<rect x="{px(x-2.5)}" y="{pz(z+2.5)}" width="{5*S+0.5}" height="{5*S+0.5}" fill="{cor(y)}"/>')

# praia (faixa de areia existente)
a(f'<path d="M{px(-8)},{pz(-34)} L{px(20)},{pz(-33)} L{px(42)},{pz(-27)} L{px(47)},{pz(-22)} L{px(48)},{pz(-30)} L{px(40)},{pz(-40)} L{px(10)},{pz(-45)} L{px(-8)},{pz(-45)} Z" fill="#f1e4b8" stroke="#d9c58a" stroke-width="1"/>')
a(f'<text x="{px(22)}" y="{pz(-41)}" font-size="15" fill="#8a7440" text-anchor="middle" font-style="italic">praia dos caranguejos</text>')

# ilhota
a(f'<ellipse cx="{px(4)}" cy="{pz(84)}" rx="{14*S}" ry="{9*S}" fill="#b9d094" stroke="#e9dcb4" stroke-width="{2*S}"/>')
a(f'<text x="{px(4)}" y="{pz(95)}" font-size="16" fill="#2c4a4c" text-anchor="middle" font-weight="bold">Ilhota</text>')

# caminhos
def caminho(p, w=3, c='#d8c49a', dash=None):
    d = 'M' + ' L'.join(f'{px(x)},{pz(z)}' for x, z in p)
    extra = f' stroke-dasharray="{dash}"' if dash else ''
    a(f'<path d="{d}" fill="none" stroke="{c}" stroke-width="{w*S}" stroke-linecap="round" stroke-linejoin="round"{extra}/>')
caminho([(-30, -43), (-22, -31), (-12, -20), (-5, -9)], 3.5)        # cais -> largo
caminho([(-3, 2), (-2, 12)], 3)                                     # largo -> igreja
caminho([(-5, -9), (5, -19), (20, -25), (30, -32)], 2.5)           # largo -> padaria -> praia
caminho([(-9, 5), (-17, 18), (-22, 24)], 2)                         # largo -> casas do norte
caminho([(-25, 28), (-14, 36), (-2, 41), (8, 48)], 2)               # rota dos fundos -> horta -> ruina -> mirante
caminho([(4, 28), (2, 39)], 2)                                      # igreja -> ruina
caminho([(5, -3), (24, -6)], 2)                                     # largo -> leste
caminho([(-36, -40), (-36, -33)], 1.5)
# tunel da mina
a(f'<path d="M{px(3)},{pz(42)} C{px(-6)},{pz(58)} {px(10)},{pz(68)} {px(4)},{pz(80)}" fill="none" stroke="#6b4b3a" stroke-width="3" stroke-dasharray="8 6"/>')
a(f'<text x="{px(-3)}" y="{pz(63)}" font-size="13" fill="#4d3528" text-anchor="end">túnel da mina (sob o mar)</text>')


# florestas fechadas (v2)
import random
random.seed(7)
def floresta(poly, nome, lx, lz):
    d='M'+' L'.join(f'{px(x)},{pz(z)}' for x,z in poly)+' Z'
    a(f'<path d="{d}" fill="#4f7a3c" stroke="#33542a" stroke-width="2" opacity="0.92"/>')
    xs=[p[0] for p in poly]; zs=[p[1] for p in poly]
    def dentro(x,z):
        c=False; n=len(poly)
        for i in range(n):
            x1,z1=poly[i]; x2,z2=poly[(i+1)%n]
            if (z1>z)!=(z2>z) and x < (x2-x1)*(z-z1)/(z2-z1)+x1: c=not c
        return c
    for _ in range(260):
        x=random.uniform(min(xs),max(xs)); z=random.uniform(min(zs),max(zs))
        if dentro(x,z):
            r=random.uniform(1.2,2.2)*S
            a(f'<circle cx="{px(x)}" cy="{pz(z)}" r="{r}" fill="#3f6a30" stroke="#2c4d22" stroke-width="1"/>')
    for i,l in enumerate(nome.split('|')):
        a(f'<text x="{px(lx)}" y="{pz(lz)+i*16}" font-size="14" fill="#fff" font-weight="bold" text-anchor="middle" stroke="#2c4d22" stroke-width="3" paint-order="stroke">{l}</text>')
floresta([(-56,-18),(-44,-20),(-40,-10),(-38,4),(-40,14),(-46,20),(-56,16)], 'Mata|oeste', -48, 0)
floresta([(31,16),(40,8),(51,6),(52,30),(46,46),(30,48),(20,44),(18,32),(26,24)], 'Mata|leste', 37, 30)
# trilhas escondidas
caminho([(-38,-22),(-46,-8),(-47,6),(-41,16),(-34,21)], 0.8, '#c9b48a', '6 6')
caminho([(26,-4),(38,10),(40,24),(30,38),(16,46)], 0.8, '#c9b48a', '6 6')

# largo
a(f'<rect x="{px(-10)}" y="{pz(4)}" width="{20*S}" height="{13*S}" rx="6" fill="#e3d3ad" stroke="#c4ad80"/>')
a(f'<text x="{px(2)}" y="{pz(-2.5)}" font-size="13" fill="#6d5a35" text-anchor="middle" font-style="italic">largo</text>')
a(f'<circle cx="{px(-4)}" cy="{pz(-5)}" r="{1.3*S}" fill="#6fa3c9" stroke="#3d6e92"/>')

CORES = {'casa': '#f3ead8', 'casa_n': '#f3ead8', 'trab': '#e8a87c', 'com': '#d98c6a', 'hist': '#b7a28e'}
def bloco(x, z, w, d, rotulo, tipo='casa', rot=0, sub=None, fs=11):
    cx, cy = px(x), pz(z)
    stroke = '#7a3e1d' if tipo != 'hist' else '#5b4636'
    dash = ' stroke-dasharray="5 4"' if tipo == 'hist' else ''
    a(f'<g transform="rotate({rot} {cx} {cy})"><rect x="{cx-w*S/2}" y="{cy-d*S/2}" width="{w*S}" height="{d*S}" fill="{CORES[tipo]}" stroke="{stroke}" stroke-width="2"{dash}/></g>')
    linhas = rotulo.split('|')
    for i, l in enumerate(linhas):
        a(f'<text x="{cx}" y="{cy + (i-(len(linhas)-1)/2)*fs*1.1 + fs*0.35}" font-size="{fs}" text-anchor="middle" fill="#2b2016" font-weight="bold">{l}</text>')

# cais
a(f'<rect x="{px(-38)}" y="{pz(-44)}" width="{4*S}" height="{16*S}" fill="#a07a52" stroke="#6b4b2e"/>')
a(f'<rect x="{px(-37)}" y="{pz(-44)}" width="{12*S}" height="{4*S}" fill="#a9a39a" stroke="#6f6a62"/>')
a(f'<text x="{px(-46)}" y="{pz(-45)}" font-size="13" fill="#2c4a4c" font-weight="bold" text-anchor="end">píer</text>')
def barco(x, z, w, d, rot, nome):
    cx, cy = px(x), pz(z)
    a(f'<g transform="rotate({rot} {cx} {cy})"><path d="M{cx-w*S/2},{cy-d*S/2+6} Q{cx},{cy-d*S/2-14} {cx+w*S/2},{cy-d*S/2+6} L{cx+w*S/2},{cy+d*S/2} L{cx-w*S/2},{cy+d*S/2} Z" fill="#f6f1e6" stroke="#4b4b4b" stroke-width="1.5"/></g>')
    a(f'<text x="{cx}" y="{cy+d*S/2+16}" font-size="11" text-anchor="middle" fill="#2c4a4c">{nome}</text>')
barco(-42.5, -53, 3.5, 9, 0, 'bote dos visitantes')
barco(-29.5, -53, 3, 7, 0, 'barco do pescador')

bloco(-28, -38.5, 10, 7, 'Galpão|do cais', 'trab')
bloco(-36, -30, 6, 7, 'Marçal|(Raul)')
bloco(-20, -36, 6, 7, 'Marçal|(Artur)')
bloco(-12, -41, 6, 6, 'Gomes')
bloco(-27, -25, 6, 7, 'Pires')
bloco(-14, -10, 6, 7, 'Moura|(Cecília)')
bloco(-17, -1, 6, 7, 'Faria|(Teresa)')
bloco(-10, 1, 6, 7, 'Venda', 'com', sub=None)
bloco(-0.5, 8.5, 6, 5, 'Oficina|(Nina)', 'trab', fs=11)
bloco(13, -5, 11, 11, 'Salão|comunitário|e escola', 'com', fs=11)
bloco(4, -17, 6, 7, 'Nogueira')
bloco(11, -18.5, 5, 6, 'Padaria', 'trab', fs=11)
bloco(22, 5, 6, 7, 'Faria|(Amélia)')
bloco(28, -10, 6, 7, 'Seixas')
bloco(34, -10, 4, 4, 'galinheiro', 'trab', fs=9)
a(f'<circle cx="{px(10)}" cy="{pz(12)}" r="{2.2*S}" fill="#8fb7d4" stroke="#3d6e92" stroke-width="2"/>')
a(f'<text x="{px(10)}" y="{pz(12)+30}" font-size="11" text-anchor="middle" fill="#24476a">cisterna</text>')
# igreja
bloco(-2, 21, 10, 15, 'Igreja', 'com', fs=14)
a(f'<rect x="{px(-4)}" y="{pz(31.5)}" width="{4*S}" height="{4*S}" fill="#d98c6a" stroke="#7a3e1d" stroke-width="2"/>')
a(f'<text x="{px(5)}" y="{pz(30)}" font-size="11" fill="#2b2016">sino</text>')
# grupo norte
bloco(-30, 24, 6, 7, 'Batista')
bloco(-21, 31, 6, 7, 'Neves')
bloco(-31, 34, 6, 7, 'Costa')
# horta
a(f'<rect x="{px(-17)}" y="{pz(42)}" width="{14*S}" height="{8*S}" fill="#6f9a4b" stroke="#4d6e32" stroke-width="2"/>')
for i in range(1, 7):
    a(f'<line x1="{px(-17)+i*2*S}" y1="{pz(42)+4}" x2="{px(-17)+i*2*S}" y2="{pz(34)-4}" stroke="#4d6e32" stroke-width="1.5"/>')
a(f'<text x="{px(-10)}" y="{pz(38)+5}" font-size="13" text-anchor="middle" fill="#fff" font-weight="bold">Horta</text>')
bloco(3, 42.5, 10, 7, 'Ruína|(entrada|da mina)', 'hist', fs=10)
a(f'<circle cx="{px(10)}" cy="{pz(50)}" r="{3*S}" fill="#e8a87c" stroke="#7a3e1d" stroke-width="2"/>')
a(f'<text x="{px(10)}" y="{pz(50)+5}" font-size="11" text-anchor="middle" font-weight="bold">Mirante</text>')
a(f'<path d="M{px(10)},{pz(53)} L{px(6)},{pz(76)}" stroke="#7a3e1d" stroke-width="1.5" stroke-dasharray="3 4"/>')
a(f'<text x="{px(12)}" y="{pz(62)}" font-size="11" fill="#7a3e1d">vista do binóculo</text>')
bloco(6, 85, 5, 5, 'Joaquim', 'casa', fs=11)
a(f'<rect x="{px(-6)}" y="{pz(88)}" width="{6*S}" height="{4*S}" fill="#6f9a4b" stroke="#4d6e32"/>')
a(f'<text x="{px(-3)}" y="{pz(88)+44}" font-size="10" text-anchor="middle" fill="#2c4a2c">mudas</text>')

# grupo norte: contorno
a(f'<ellipse cx="{px(-28)}" cy="{pz(29.5)}" rx="{11*S}" ry="{12*S}" fill="none" stroke="#5b4636" stroke-width="1.5" stroke-dasharray="4 5"/>')

# zonas (rotulos)
def zona(x, z, t):
    for i,l in enumerate(t.split('|')):
        a(f'<text x="{px(x)}" y="{pz(z)+i*17}" font-size="15" fill="#3e5b2c" font-style="italic" text-anchor="middle" opacity="0.85">{l}</text>')
zona(-50, -38, 'cais')
zona(-44, 41, 'borda norte')



# segredos das matas (v3)
caminho([(44,44),(40,58),(18,80)], 0.6, '#e9dcb4', '3 5')
a(f'<text x="{px(36)}" y="{pz(64)}" font-size="12" fill="#2c4a4c">travessia na maré baixa</text>')
SEG=[('A',44,44),('B',-51,9),('C',-46,-14),('D',37,6)]
for l,x,z in SEG:
    a(f'<rect x="{px(x)-9}" y="{pz(z)-9}" width="18" height="18" transform="rotate(45 {px(x)} {pz(z)})" fill="#ffd34d" stroke="#6b4a00" stroke-width="2"/>')
    a(f'<text x="{px(x)}" y="{pz(z)+4}" font-size="11" text-anchor="middle" fill="#3b2a00" font-weight="bold">{l}</text>')

# pontos candidatos da lagarta rosa (v3)
LAG=[(-12,35.5),(10,15.5),(18.5,-11),(-9,20),(-49,-5),(-45,13),(41,17),(26,43),(8.5,39.5),(32,-5),(5,-1)]
for i,(x,z) in enumerate(LAG,1):
    a(f'<circle cx="{px(x)}" cy="{pz(z)}" r="9" fill="#ff5fa8" stroke="#7a1446" stroke-width="2"/>')
    a(f'<text x="{px(x)}" y="{pz(z)+4}" font-size="10" text-anchor="middle" fill="#fff" font-weight="bold">{i}</text>')

# norte e escala
a(f'<g transform="translate({W-60},60)"><path d="M0,-30 L12,10 L0,2 L-12,10 Z" fill="#2c4a4c"/><text y="30" font-size="16" text-anchor="middle" fill="#2c4a4c" font-weight="bold">N</text></g>')
a(f'<g transform="translate(30,{H-40})"><rect width="{20*S}" height="8" fill="#2c4a4c"/><rect width="{10*S}" height="8" fill="#fff" stroke="#2c4a4c"/><text y="-6" font-size="12" fill="#2c4a4c">0</text><text x="{10*S}" y="-6" font-size="12" fill="#2c4a4c" text-anchor="middle">10</text><text x="{20*S}" y="-6" font-size="12" fill="#2c4a4c" text-anchor="middle">20 m</text></g>')
# legenda
lx = 210; ly = H - 62
itens = [('#f3ead8', 'casa'), ('#e8a87c', 'trabalho'), ('#d98c6a', 'uso comum'), ('#b7a28e', 'história'), ('#3f6a30', 'mata fechada'), ('#ff5fa8', 'lagarta'), ('#ffd34d', 'segredo')]
xx = lx - 10
for i, (c, t) in enumerate(itens):
    a(f'<rect x="{xx}" y="{ly}" width="16" height="14" fill="{c}" stroke="#7a3e1d"/><text x="{xx + 21}" y="{ly+12}" font-size="12" fill="#2b2016">{t}</text>')
    xx += 21 + len(t)*7 + 14
alts = [('#e9dcb4', '0–2 m'), ('#cfdca6', '2–6'), ('#b9d094', '6–10'), ('#a5c283', '10–14'), ('#91b273', '14–18'), ('#7fa264', '18+')]
for i, (c, t) in enumerate(alts):
    a(f'<rect x="{lx + i*80}" y="{ly+26}" width="18" height="14" fill="{c}"/><text x="{lx + i*80 + 24}" y="{ly+38}" font-size="12" fill="#2b2016">{t}</text>')
a(f'<text x="{lx + 490}" y="{ly+38}" font-size="12" fill="#2b2016">altura do terreno atual</text>')
a(f'<text x="{W/2}" y="28" font-size="20" text-anchor="middle" fill="#1f3a3c" font-weight="bold">Freyja · planta proposta da ilha (v3, 08/12/2026)</text>')
a('</svg>')
open('/tmp/mapa/planta.svg', 'w').write('\n'.join(out))
print(W, H)
