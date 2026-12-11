#!/usr/bin/env python3
"""Gera as plantas baixas (SVG) e o JSON a partir de dados.py.
Uso: python3 desenhar.py <pasta de saída>"""
import json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from dados import TODAS

S = 70            # px por metro
M = 50            # margem em px
PAREDE = 0.15     # espessura de parede em m
FONTE = 'DejaVu Sans, Helvetica, Arial, sans-serif'
COR = {'m': '#e8dcc4', 'e': '#8a6f5a', 'p': '#d9714e', 'a': '#a9cfd6'}
TXT = {'m': '#4a3f33', 'e': '#ffffff', 'p': '#ffffff', 'a': '#24474d'}

def br(v):
    s = f'{v:.2f}'.rstrip('0').rstrip('.')
    return s.replace('.', ',')

def esc(t):
    return t.replace('&', '&amp;').replace('<', '&lt;').replace('>', '&gt;').replace('"', '&quot;')

def caixa(b):
    xs, ys = [0, b['base'][0]], [0, b['base'][1]]
    for p in b['pisos']:
        for s in p['salas']:
            xs += [s['r'][0], s['r'][2]]; ys += [s['r'][1], s['r'][3]]
        for e in p['escadas']:
            xs += [e['r'][0], e['r'][2]]; ys += [e['r'][1], e['r'][3]]
        for m in p['moveis']:
            xs += [m['x'], m['x'] + m['w']]; ys += [m['y'], m['y'] + m['h']]
    for pt in b.get('casco', []):
        xs.append(pt[0]); ys.append(pt[1])
    return min(xs) - 0.45, min(ys) - 0.45, max(xs) + 0.45, max(ys) + 0.45

def texto_ajustado(a, cx, cy, larg, alt, t, cor, tam=11, peso='normal', minimo=7):
    """Escreve t centrado em (cx, cy), reduzindo a fonte ou quebrando em duas linhas para caber."""
    def cabe(s, f):
        return len(s) * f * 0.56 <= larg
    f = tam
    while f > minimo and not cabe(t, f):
        f -= 0.5
    linhas = [t]
    if not cabe(t, f) and ' ' in t:
        ps = t.split(' ')
        melhor = None
        for i in range(1, len(ps)):
            l1, l2 = ' '.join(ps[:i]), ' '.join(ps[i:])
            w = max(len(l1), len(l2))
            if melhor is None or w < melhor[0]:
                melhor = (w, l1, l2)
        linhas = [melhor[1], melhor[2]]
        f = tam
        while f > minimo and not all(cabe(l, f) for l in linhas):
            f -= 0.5
    h = f * 1.15
    y0 = cy - h * (len(linhas) - 1) / 2 + f * 0.35
    for i, l in enumerate(linhas):
        a(f'<text x="{cx:.1f}" y="{y0 + i * h:.1f}" font-size="{f}" fill="{cor}" font-weight="{peso}" text-anchor="middle">{esc(l)}</text>')

def inter(a, b):
    w = min(a[2], b[2]) - max(a[0], b[0]); h = min(a[3], b[3]) - max(a[1], b[1])
    return w * h if w > 0 and h > 0 else 0

def obstaculos(p, bw, bd):
    obs = [[m['x'], m['y'], m['x'] + m['w'], m['y'] + m['h']] for m in p['moveis']]
    for d in p['portas']:
        w = d['w']
        if d['o'] == 'h':
            obs.append([d['x'] - w / 2, d['y'] - w, d['x'] + w / 2, d['y'] + w])
        else:
            obs.append([d['x'] - w, d['y'] - w / 2, d['x'] + w, d['y'] + w / 2])
    for e in p['escadas']:
        obs.append(e['r'])
    for s in p['salas']:
        if s['tipo'] in ('fechado', 'vao'):
            obs.append(s['r'])
    return obs

def melhor_lugar(cands, larg, alt, obs, ocupados):
    melhor = None
    for i, (x, y) in enumerate(cands):
        r = [x, y - alt, x + larg, y]
        sc = sum(inter(r, o) for o in obs) + 3 * sum(inter(r, o) for o in ocupados) + i * 1e-4
        if melhor is None or sc < melhor[0]:
            melhor = (sc, x, y)
    return melhor[1], melhor[2]

def desenhar(b):
    import copy
    b = copy.deepcopy(b)
    bw_, bd_ = b['base']
    if not b.get('sem_paredes') and not b.get('casco'):
        for p_ in b['pisos']:
            for m in p_['moveis']:
                dentro = m['x'] >= -0.01 and m['y'] >= -0.01 and m['x'] + m['w'] <= bw_ + 0.01 and m['y'] + m['h'] <= bd_ + 0.01
                if dentro:
                    m['x'] = min(max(m['x'], 0.09), bw_ - 0.09 - m['w'])
                    m['y'] = min(max(m['y'], 0.09), bd_ - 0.09 - m['h'])
    x0, y0, x1, y1 = caixa(b)
    lw, lh = (x1 - x0) * S, (y1 - y0) * S
    n = len(b['pisos'])
    gap = 60
    W = int(M * 2 + n * lw + (n - 1) * gap)
    H = int(M + 60 + lh + 30 + 140)
    W = max(W, 1000)
    out = []
    a = out.append
    a(f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}" font-family="{FONTE}">')
    a(f'<defs><pattern id="hach" width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">'
      f'<line x1="0" y1="0" x2="0" y2="8" stroke="#b8b0a4" stroke-width="2"/></pattern></defs>')
    a(f'<rect width="{W}" height="{H}" fill="#fbf8f2"/>')
    titulo = b['nome'] + (f' · {b["quem"]}' if b.get('quem') else '')
    a(f'<text x="{M}" y="{M - 12}" font-size="22" font-weight="bold" fill="#2f2a24">{esc(titulo)}</text>')
    a(f'<text x="{M}" y="{M + 12}" font-size="13" fill="#6b6257">Base externa {br(b["base"][0])} × {br(b["base"][1])} m · '
      f'grade de 0,90 m (linhas fortes a cada 1,80 m, um painel) · medidas de eixo a eixo das paredes</text>')
    top = M + 60
    for k, p in enumerate(b['pisos']):
        ox = M + k * (lw + gap)
        X = lambda x: ox + (x - x0) * S
        Y = lambda y: top + (y1 - y) * S
        def ret(r, **kw):
            xa, ya, xb, yb = r
            attrs = ' '.join(f'{kk.replace("_", "-")}="{v}"' for kk, v in kw.items())
            a(f'<rect x="{X(min(xa, xb)):.1f}" y="{Y(max(ya, yb)):.1f}" width="{abs(xb - xa) * S:.1f}" height="{abs(yb - ya) * S:.1f}" {attrs}/>')
        a(f'<text x="{ox}" y="{top - 10}" font-size="15" font-weight="bold" fill="#2f2a24">{esc(p["nome"])}</text>')
        # grade
        import math
        gx = math.floor(x0 / 0.9) * 0.9
        while gx <= x1 + 1e-6:
            forte = abs(round(gx / 1.8) * 1.8 - gx) < 1e-6
            a(f'<line x1="{X(gx):.1f}" y1="{Y(y1):.1f}" x2="{X(gx):.1f}" y2="{Y(y0):.1f}" stroke="{"#d6cbb8" if forte else "#ece4d6"}" stroke-width="1"/>')
            gx += 0.9
        gy = math.floor(y0 / 0.9) * 0.9
        while gy <= y1 + 1e-6:
            forte = abs(round(gy / 1.8) * 1.8 - gy) < 1e-6
            a(f'<line x1="{X(x0):.1f}" y1="{Y(gy):.1f}" x2="{X(x1):.1f}" y2="{Y(gy):.1f}" stroke="{"#d6cbb8" if forte else "#ece4d6"}" stroke-width="1"/>')
            gy += 0.9
        bw, bd = b['base']
        if b.get('casco'):
            pts = ' '.join(f'{X(px):.1f},{Y(py):.1f}' for px, py in b['casco'])
            a(f'<polygon points="{pts}" fill="#d9bf98" stroke="#6b4f33" stroke-width="4"/>')
        elif not b.get('sem_paredes') and not b.get('ruina'):
            ret([0, 0, bw, bd], fill='#ffffff')
        # cômodos: preenchimentos
        for s in p['salas']:
            t = s['tipo']
            if t == 'sala':
                ret(s['r'], fill='#ffffff')
            elif t == 'fechado':
                ret(s['r'], fill='url(#hach)')
            elif t == 'externo':
                ret(s['r'], fill='#f1ead9')
            elif t == 'tunel':
                ret(s['r'], fill='#cfc6b8')
            elif t == 'tanque':
                ret(s['r'], fill='#b9cfd2')
        # escadas
        for e in p['escadas']:
            xa, ya, xb, yb = e['r']
            ret(e['r'], fill='#efe6d6', stroke='#8a7d6b', stroke_width=1.5)
            horiz = e['s'] in ('+x', '-x')
            comp = (xb - xa) if horiz else (yb - ya)
            nd = max(2, int(round(comp / 0.25)))
            for i in range(1, nd):
                if horiz:
                    xx = xa + comp * i / nd
                    a(f'<line x1="{X(xx):.1f}" y1="{Y(ya):.1f}" x2="{X(xx):.1f}" y2="{Y(yb):.1f}" stroke="#b5a68f" stroke-width="1"/>')
                else:
                    yy = ya + comp * i / nd
                    a(f'<line x1="{X(xa):.1f}" y1="{Y(yy):.1f}" x2="{X(xb):.1f}" y2="{Y(yy):.1f}" stroke="#b5a68f" stroke-width="1"/>')
            cx, cy = (xa + xb) / 2, (ya + yb) / 2
            if horiz:
                sa, sb = (xa + 0.2, xb - 0.2) if e['s'] == '+x' else (xb - 0.2, xa + 0.2)
                a(f'<line x1="{X(sa):.1f}" y1="{Y(cy):.1f}" x2="{X(sb):.1f}" y2="{Y(cy):.1f}" stroke="#5b4a36" stroke-width="2" marker-end="url(#seta)"/>')
            else:
                sa, sb = (ya + 0.2, yb - 0.2) if e['s'] == '+y' else (yb - 0.2, ya + 0.2)
                a(f'<line x1="{X(cx):.1f}" y1="{Y(sa):.1f}" x2="{X(cx):.1f}" y2="{Y(sb):.1f}" stroke="#5b4a36" stroke-width="2" marker-end="url(#seta)"/>')
            if horiz:
                a(f'<text x="{X(cx):.1f}" y="{Y(cy) - 6:.1f}" font-size="10" fill="#5b4a36" text-anchor="middle">{esc(e["nome"])}</text>')
            else:
                a(f'<text x="{X(cx) + 4:.1f}" y="{Y(cy):.1f}" font-size="10" fill="#5b4a36" text-anchor="middle" transform="rotate(-90 {X(cx) + 4:.1f} {Y(cy):.1f})">{esc(e["nome"])}</text>')
        # móveis
        for m in p['moveis']:
            r = [m['x'], m['y'], m['x'] + m['w'], m['y'] + m['h']]
            ret(r, fill=COR[m['tipo']], stroke='#7a6a55' if m['tipo'] != 'p' else '#9c3f22', stroke_width=1.2, rx=2)
        # paredes dos cômodos
        for s in p['salas']:
            t = s['tipo']
            if t in ('sala', 'fechado'):
                ret(s['r'], fill='none', stroke='#3b342c', stroke_width=PAREDE * S)
            elif t == 'zona':
                pass
            elif t == 'vao':
                ret(s['r'], fill='none', stroke='#8a7d6b', stroke_width=1.5, stroke_dasharray='6 4')
                xa, ya, xb, yb = s['r']
                a(f'<line x1="{X(xa):.1f}" y1="{Y(ya):.1f}" x2="{X(xb):.1f}" y2="{Y(yb):.1f}" stroke="#c9bca7" stroke-width="1"/>')
                a(f'<line x1="{X(xa):.1f}" y1="{Y(yb):.1f}" x2="{X(xb):.1f}" y2="{Y(ya):.1f}" stroke="#c9bca7" stroke-width="1"/>')
            elif t == 'externo':
                ret(s['r'], fill='none', stroke='#6b5a45', stroke_width=3, stroke_dasharray='10 5')
            elif t == 'tunel':
                ret(s['r'], fill='none', stroke='#5b5246', stroke_width=5)
            elif t == 'tanque':
                ret(s['r'], fill='none', stroke='#5b6b6e', stroke_width=0.3 * S)
        if b.get('ruina'):
            for sx0, sy0, sx1, sy1 in b['muros']:
                a(f'<line x1="{X(sx0):.1f}" y1="{Y(sy0):.1f}" x2="{X(sx1):.1f}" y2="{Y(sy1):.1f}" stroke="#7d7466" stroke-width="{0.4 * S}" stroke-linecap="butt"/>')
        elif not b.get('sem_paredes') and not b.get('casco'):
            ret([0, 0, bw, bd], fill='none', stroke='#2a241e', stroke_width=0.2 * S)
        # janelas
        for j in p['janelas']:
            hw = j['w'] / 2
            if j['o'] == 'h':
                r = [j['x'] - hw, j['y'] - 0.11, j['x'] + hw, j['y'] + 0.11]
                ret(r, fill='#ffffff', stroke='none')
                for dy in (-0.05, 0.05):
                    a(f'<line x1="{X(j["x"] - hw):.1f}" y1="{Y(j["y"] + dy):.1f}" x2="{X(j["x"] + hw):.1f}" y2="{Y(j["y"] + dy):.1f}" stroke="#4f8fa0" stroke-width="2"/>')
            else:
                r = [j['x'] - 0.11, j['y'] - hw, j['x'] + 0.11, j['y'] + hw]
                ret(r, fill='#ffffff', stroke='none')
                for dx in (-0.05, 0.05):
                    a(f'<line x1="{X(j["x"] + dx):.1f}" y1="{Y(j["y"] - hw):.1f}" x2="{X(j["x"] + dx):.1f}" y2="{Y(j["y"] + hw):.1f}" stroke="#4f8fa0" stroke-width="2"/>')
        # portas
        for d in p['portas']:
            hw = d['w'] / 2
            if d['o'] == 'h':
                ret([d['x'] - hw, d['y'] - 0.12, d['x'] + hw, d['y'] + 0.12], fill='#ffffff', stroke='none')
                sgn = 1 if d['y'] < bd / 2 or d['y'] <= 0 else -1
                if d['y'] >= bd - 1e-6:
                    sgn = -1
                sgn = d.get('abre', sgn)
                if d['w'] >= 1.5:
                    for lado in (-1, 1):
                        hx = d['x'] + lado * hw
                        ex, ey = hx, d['y'] + sgn * hw
                        a(f'<line x1="{X(hx):.1f}" y1="{Y(d["y"]):.1f}" x2="{X(ex):.1f}" y2="{Y(ey):.1f}" stroke="#7a4a2a" stroke-width="2"/>')
                        sw = (1 if sgn > 0 else 0) if lado < 0 else (0 if sgn > 0 else 1)
                        a(f'<path d="M{X(ex):.1f},{Y(ey):.1f} A{hw * S:.1f},{hw * S:.1f} 0 0 {sw} {X(d["x"]):.1f},{Y(d["y"]):.1f}" fill="none" stroke="#b08a6a" stroke-width="1" stroke-dasharray="3 3"/>')
                    hx = None
                else:
                    hx, hy = d['x'] - hw, d['y']
                    ex, ey = hx, hy + sgn * d['w']
                if hx is None:
                    pass
                else:
                  a(f'<line x1="{X(hx):.1f}" y1="{Y(hy):.1f}" x2="{X(ex):.1f}" y2="{Y(ey):.1f}" stroke="#7a4a2a" stroke-width="2"/>')
                  sweep = 1 if sgn > 0 else 0
                  a(f'<path d="M{X(ex):.1f},{Y(ey):.1f} A{d["w"] * S:.1f},{d["w"] * S:.1f} 0 0 {sweep} {X(d["x"] + hw):.1f},{Y(hy):.1f}" fill="none" stroke="#b08a6a" stroke-width="1" stroke-dasharray="3 3"/>')
            else:
                ret([d['x'] - 0.12, d['y'] - hw, d['x'] + 0.12, d['y'] + hw], fill='#ffffff', stroke='none')
                sgn = 1 if d['x'] < bw / 2 or d['x'] <= 0 else -1
                if d['x'] >= bw - 1e-6:
                    sgn = -1
                sgn = d.get('abre', sgn)
                hx, hy = d['x'], d['y'] - hw
                ex, ey = hx + sgn * d['w'], hy
                a(f'<line x1="{X(hx):.1f}" y1="{Y(hy):.1f}" x2="{X(ex):.1f}" y2="{Y(ey):.1f}" stroke="#7a4a2a" stroke-width="2"/>')
                sweep = 0 if sgn > 0 else 1
                a(f'<path d="M{X(ex):.1f},{Y(ey):.1f} A{d["w"] * S:.1f},{d["w"] * S:.1f} 0 0 {sweep} {X(hx):.1f},{Y(d["y"] + hw):.1f}" fill="none" stroke="#b08a6a" stroke-width="1" stroke-dasharray="3 3"/>')
            if d.get('obs'):
                ox_, oy_ = (d['x'], d['y'] - 0.35) if d['o'] == 'h' else (d['x'], d['y'])
                if d['o'] == 'h' and d['y'] >= bd - 1e-6:
                    oy_ = d['y'] + 0.35
                if d['o'] == 'v':
                    ox_ = d['x'] + (0.45 if d['x'] >= bw - 1e-6 else -0.45)
                    a(f'<text x="{X(ox_):.1f}" y="{Y(oy_):.1f}" font-size="10" fill="#7a4a2a" text-anchor="middle" transform="rotate(-90 {X(ox_):.1f} {Y(oy_):.1f})">{esc(d["obs"])}</text>')
                else:
                    a(f'<text x="{X(ox_):.1f}" y="{Y(oy_) + 4:.1f}" font-size="10" fill="#7a4a2a" text-anchor="middle">{esc(d["obs"])}</text>')
        # rótulos dos móveis
        for m in p['moveis']:
            cx, cy = X(m['x'] + m['w'] / 2), Y(m['y'] + m['h'] / 2)
            pw, ph = m['w'] * S, m['h'] * S
            cor = TXT[m['tipo']]
            def cabe_dentro():
                larg, alt = (pw, ph) if not (ph > pw * 1.6 and pw < 45) else (ph, pw)
                ps = m['nome'].split(' ')
                L = min([max(len(' '.join(ps[:i])), len(' '.join(ps[i:]))) for i in range(1, len(ps))] or [len(m['nome'])])
                if len(m['nome']) * 7 * 0.56 <= larg - 4 and alt >= 10:
                    return True
                return L * 7 * 0.56 <= larg - 4 and alt >= 18
            if min(m['w'], m['h']) >= 0.3 and cabe_dentro():
                if ph > pw * 1.6 and pw < 45:
                    a(f'<g transform="rotate(-90 {cx:.1f} {cy:.1f})">')
                    texto_ajustado(a, cx, cy, ph - 4, pw, m['nome'], cor, tam=10)
                    a('</g>')
                else:
                    texto_ajustado(a, cx, cy, pw - 4, ph, m['nome'], cor, tam=10)
            else:
                # peça fina de parede: rótulo ao lado, no lado mais livre
                cor = '#9c3f22' if m['tipo'] == 'p' else '#4a3f33'
                obs_m = [[o['x'], o['y'], o['x'] + o['w'], o['y'] + o['h']] for o in p['moveis'] if o is not m]
                for sl in p['salas']:
                    if sl['tipo'] in ('sala', 'fechado'):
                        xa_, ya_, xb_, yb_ = sl['r']
                        obs_m += [[xa_ - 0.08, ya_, xa_ + 0.08, yb_], [xb_ - 0.08, ya_, xb_ + 0.08, yb_],
                                  [xa_, ya_ - 0.08, xb_, ya_ + 0.08], [xa_, yb_ - 0.08, xb_, yb_ + 0.08]]
                        if sl['tipo'] == 'fechado':
                            obs_m.append(sl['r'])
                lt = (len(m['nome']) * 9 * 0.58 + 4) / S
                ht = 12 / S
                if m['w'] < m['h']:
                    yc = m['y'] + m['h'] / 2
                    op = [('start', [m['x'] + m['w'] + 0.06, yc - ht / 2, m['x'] + m['w'] + 0.06 + lt, yc + ht / 2]),
                          ('end', [m['x'] - 0.06 - lt, yc - ht / 2, m['x'] - 0.06, yc + ht / 2])]
                    fora = lambda r: (r[0] < 0 or r[2] > bw) * 5
                    anc, r = min(op, key=lambda o: sum(inter(o[1], q) for q in obs_m) + fora(o[1]))
                    tx = X(r[0]) if anc == 'start' else X(r[2])
                    a(f'<text x="{tx:.1f}" y="{cy + 3:.1f}" font-size="9" fill="{cor}" text-anchor="{anc}" font-style="italic" stroke="#ffffff" stroke-width="3" paint-order="stroke">{esc(m["nome"])}</text>')
                else:
                    xc = m['x'] + m['w'] / 2
                    op = [[xc - lt / 2, m['y'] + m['h'] + 0.05, xc + lt / 2, m['y'] + m['h'] + 0.05 + ht],
                          [xc - lt / 2, m['y'] - 0.05 - ht, xc + lt / 2, m['y'] - 0.05]]
                    fora = lambda r: (r[1] < 0 or r[3] > bd) * 5
                    r = min(op, key=lambda o: sum(inter(o, q) for q in obs_m) + fora(o))
                    a(f'<text x="{cx:.1f}" y="{Y(r[1]) - 3:.1f}" font-size="9" fill="{cor}" text-anchor="middle" font-style="italic" stroke="#ffffff" stroke-width="3" paint-order="stroke">{esc(m["nome"])}</text>')
        # rótulos dos cômodos
        obs = obstaculos(p, bw, bd)
        ocupados = []
        for s in p['salas']:
            if not s['nome']:
                continue
            xa, ya, xb, yb = s['r']
            dims = f'{br(xb - xa)} × {br(yb - ya)} m'
            t = s['tipo']
            if t == 'fechado':
                a(f'<text x="{X((xa + xb) / 2):.1f}" y="{Y((ya + yb) / 2):.1f}" font-size="10" fill="#4a3f33" text-anchor="middle" font-weight="bold">{esc(s["nome"])}</text>')
                a(f'<text x="{X((xa + xb) / 2):.1f}" y="{Y((ya + yb) / 2) + 12:.1f}" font-size="9" fill="#6b6257" text-anchor="middle">fechado</text>')
                continue
            if t == 'vao':
                a(f'<text x="{X((xa + xb) / 2):.1f}" y="{Y((ya + yb) / 2) + 4:.1f}" font-size="10" fill="#8a7d6b" text-anchor="middle">{esc(s["nome"])}</text>')
                continue
            if min(xb - xa, yb - ya) < 1.3 and t != 'tunel':
                a(f'<text x="{X((xa + xb) / 2):.1f}" y="{Y((ya + yb) / 2) + 3:.1f}" font-size="9" fill="#4a3f33" text-anchor="middle" font-weight="bold" stroke="#ffffff" stroke-width="3" paint-order="stroke">{esc(s["nome"])}</text>')
                continue
            rot = f'{s["nome"]} · {dims}'
            fs = 11
            larg = (len(rot) * fs * 0.6 + 8) / S
            duas = False
            if larg > (xb - xa) - 0.1:
                duas = True
                larg = (max(len(s['nome']), len(dims)) * fs * 0.6 + 8) / S
            alt = (32 if duas else 16) / S
            if larg > (xb - xa) - 0.05 and (yb - ya) > (xb - xa):
                # cômodo estreito e comprido: rótulo vertical no meio
                cx, cy = X((xa + xb) / 2), Y((ya + yb) / 2)
                a(f'<text x="{cx:.1f}" y="{cy:.1f}" font-size="10" fill="#2f2a24" text-anchor="middle" transform="rotate(-90 {cx:.1f} {cy:.1f})"><tspan font-weight="bold">{esc(s["nome"])}</tspan> · {dims}</text>')
                continue
            m_ = 0.1
            cands = [(xa + m_, yb - m_), (xa + m_, ya + alt + m_), (xb - larg - m_, yb - m_), (xb - larg - m_, ya + alt + m_),
                     ((xa + xb - larg) / 2, yb - m_), ((xa + xb - larg) / 2, ya + alt + m_),
                     (xa + m_, (ya + yb + alt) / 2), (xb - larg - m_, (ya + yb + alt) / 2), ((xa + xb - larg) / 2, (ya + yb + alt) / 2)]
            lx_m, ly_m = melhor_lugar(cands, larg, alt, obs, ocupados)
            ocupados.append([lx_m, ly_m - alt, lx_m + larg, ly_m])
            lx, ly = X(lx_m) + 4, Y(ly_m) + 12
            a(f'<rect x="{lx - 3:.1f}" y="{ly - 11:.1f}" width="{larg * S - 2:.1f}" height="{alt * S - 1:.1f}" fill="#fbf8f2" fill-opacity="0.85" rx="2"/>')
            if duas:
                a(f'<text x="{lx:.1f}" y="{ly:.1f}" font-size="{fs}" fill="#2f2a24" font-weight="bold">{esc(s["nome"])}</text>')
                a(f'<text x="{lx:.1f}" y="{ly + 14:.1f}" font-size="{fs - 1}" fill="#2f2a24">{dims}</text>')
            else:
                a(f'<text x="{lx:.1f}" y="{ly:.1f}" font-size="{fs}" fill="#2f2a24"><tspan font-weight="bold">{esc(s["nome"])}</tspan> · {dims}</text>')
        # frente
        if not b.get('casco') and b['id'] != 'mina':
            fy = Y(y0) + 22
            a(f'<text x="{X(bw / 2):.1f}" y="{fy:.1f}" font-size="12" fill="#6b6257" text-anchor="middle">▲ frente (fachada principal)</text>')
    # rodapé: escala e legenda
    fy = H - 100
    a(f'<g transform="translate({M},{fy})">')
    for i in range(5):
        a(f'<rect x="{i * S}" y="0" width="{S}" height="8" fill="{"#2f2a24" if i % 2 == 0 else "#ffffff"}" stroke="#2f2a24" stroke-width="1"/>')
    for i in range(6):
        a(f'<text x="{i * S}" y="24" font-size="11" fill="#2f2a24" text-anchor="middle">{i}</text>')
    a(f'<text x="{5 * S + 12}" y="10" font-size="11" fill="#2f2a24">m</text>')
    lx = 0
    a('<g transform="translate(0,46)">')
    itens = [('#e8dcc4', 'móvel'), ('#8a6f5a', 'fogão, forno'), ('#a9cfd6', 'pia, água'), ('#d9714e', 'objeto de missão ou pista')]
    for cor, nome in itens:
        a(f'<rect x="{lx}" y="-2" width="16" height="12" fill="{cor}" stroke="#7a6a55"/>')
        a(f'<text x="{lx + 22}" y="9" font-size="11" fill="#2f2a24">{nome}</text>')
        lx += 22 + len(nome) * 6.6 + 24
    a(f'<rect x="{lx}" y="-2" width="16" height="12" fill="url(#hach)" stroke="#7a6a55"/>')
    a(f'<text x="{lx + 22}" y="9" font-size="11" fill="#2f2a24">porta fechada, sem interior</text>')
    a('</g></g>')
    a('<defs><marker id="seta" markerWidth="10" markerHeight="10" refX="8" refY="5" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#5b4a36"/></marker></defs>')
    a('</svg>')
    return '\n'.join(out)

def main():
    saida = sys.argv[1] if len(sys.argv) > 1 else '.'
    os.makedirs(os.path.join(saida, 'svg'), exist_ok=True)
    for b in TODAS:
        with open(os.path.join(saida, 'svg', b['id'] + '.svg'), 'w') as f:
            f.write(desenhar(b))
    with open(os.path.join(saida, 'plantas.json'), 'w') as f:
        json.dump({'unidade': 'metro', 'eixos': 'x = largura (esquerda para direita), y = profundidade (fachada principal em y = 0)',
                   'grade': {'painel': 1.8, 'meio_painel': 0.9, 'pe_direito': 2.6, 'entre_pisos': 2.9, 'porta': [0.98, 2.09]},
                   'construcoes': TODAS}, f, ensure_ascii=False, indent=1)
    print(len(TODAS), 'plantas')

if __name__ == '__main__':
    main()
