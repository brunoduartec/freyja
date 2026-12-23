"""Muros de arrimo da spec 238 -> Sculta/Pipe/Muro_<id>_<trecho>.pipe e COL_Muro_<id>_<trecho>.pipe.

python3 Source/Blender/Escadas/Sculta/muros.py [--chao <pasta com terreno.py>]   (--chao remede o terreno no muros.json)
Fonte única: ../muros.json. Origem de cada muro: começo do primeiro trecho na cota do platô; Sculta (x,y,z) = Unity (x,z,y).
npx -y sculta-3d@0.4.7 eval --scene --out output/Escadas238/GLB/X.glb Source/Blender/Escadas/Sculta/Pipe/X.pipe
"""
import json, sys
from math import atan2, degrees, hypot
from pathlib import Path
from random import Random

AQUI = Path(__file__).resolve().parent
sys.path.insert(0, str(AQUI.parents[1]/"Mirante/Sculta"))
import mirante
from mirante import PEDRAS, Peca, bloco, f
mirante.PIPE = AQUI/"Pipe"; mirante.PIPE.mkdir(exist_ok=True)

FONTE = AQUI.parent/"muros.json"
D = json.loads(FONTE.read_text())
E, P, BAL = D["espessura"], D["pilar"], D["balanco"]
CAPA, PASSO, SOBRA = .10, .25, .5              # espessura da capa, passo do perfil do chão, sobra além das pontas


def eixo(t):
    (ax, az), (bx, bz) = t["inicio"], t["fim"]
    L = hypot(bx-ax, bz-az)
    return (ax, az), ((bx-ax)/L, (bz-az)/L), tuple(t["normal"]), L


def medir(pasta):
    sys.path.insert(0, pasta)
    from terreno import altura
    for m in D["muros"]:
        for t in m["trechos"]:
            a, u, n, L = eixo(t)
            h = lambda s, w: float(altura(a[0]+u[0]*s+n[0]*w, a[1]+u[1]*s+n[1]*w))
            ss = [i*PASSO-SOBRA for i in range(int((L+2*SOBRA)/PASSO)+2)]
            t["chao"] = {k: [round(min(h(s, w) for w in ws), 2) for s in ss] for k, ws in (
                ("fora", (E/2, E/2+.25)), ("dentro", (-E/2, -E/2-.15)), ("fundo", (E/2+1.0, E/2+.6, E/2, 0, -E/2)))}
    txt = json.dumps(D, ensure_ascii=False, indent=1)
    import re
    FONTE.write_text(re.sub(r"\[[^\[\]{}]*\]", lambda g: " ".join(g.group().split()), txt)+"\n")


def chao(t, k, s0, s1):                        # menor cota do terreno entre s0 e s1
    v = t["chao"][k]; i = max(0, int((s0+SOBRA)/PASSO)); j = min(len(v), int((s1+SOBRA)/PASSO)+2)
    return min(v[i:j])


def cortes(x0, x1, lo, hi, antes, rnd):        # divide o vão em pedras de lo..hi, sem junta sobre junta
    L = x1-x0
    if L <= hi: return [x0, x1]
    melhor, nota = None, 9
    for _ in range(300):
        c = [x0]
        while x1-c[-1] > hi: c.append(c[-1]+rnd.uniform(lo, hi))
        resto = x1-c[-1]
        if resto < lo: c[-1] -= lo-resto
        c.append(x1)
        ruim = sum(1 for q in c[1:-1] if any(abs(q-a) < .11 for a in antes))
        ruim += 10*sum(1 for p, q in zip(c, c[1:]) if not lo*.75 <= q-p <= hi+.001)
        if ruim < nota: melhor, nota = c, ruim
        if not ruim: break
    return melhor


def pedra(u0, u1, z0, z1, a, u, n, w, j, rnd, fundo=.05, cham=.022):
    """Pedra de face: tronco de 2 seções (8 triângulos no FBX), a frente chanfrada a `w` da linha da face."""
    d = lambda: rnd.uniform(-j, j)
    tras = [(u0+d(), z0+d()*.6), (u1+d(), z0+d()*.6), (u1+d(), z1+d()*.6), (u0+d(), z1+d()*.6)]
    frente = [(x+(cham if i in (0, 3) else -cham), y+(cham if i < 2 else -cham)) for i, (x, y) in enumerate(tras)]
    yaw = degrees(atan2(n[1], n[0]))+90
    ex = (-n[1], n[0]); sinal = ex[0]*u[0]+ex[1]*u[1]           # +1 se o eixo local acompanha o trecho
    if sinal < 0:
        troca = lambda q: [(-q[i][0], q[i][1]) for i in (1, 0, 3, 2)]
        tras, frente = troca(tras), troca(frente)
    o = (a[0]+n[0]*(E/2+w-fundo), a[1]+n[1]*(E/2+w-fundo))
    return f"loft({f([(0.0, tras), (float(fundo), frente)])}) | rot(90,0,{f(float(yaw))}) | move{f((float(o[0]), float(o[1]), 0.0))}"


def placa(cx, cy, sx, sy, z0, z1, cham):       # bloco chanfrado em cima e embaixo (ou só em cima, se cham = (0, c))
    r = lambda c: [(cx-sx/2+c, cy-sy/2+c), (cx+sx/2-c, cy-sy/2+c), (cx+sx/2-c, cy+sy/2-c), (cx-sx/2+c, cy+sy/2-c)]
    cb, ct = cham
    sec = ([(z0, r(cb)), (z0+cb, r(0))] if cb else [(z0, r(0))]) + [(z1-ct, r(0)), (z1, r(ct))]
    return f"loft({f([(float(z), p) for z, p in sec])})"


def cor(m, rnd, z):                            # z em relação ao platô: mais musgo perto do chão e nos muros da Horta
    if rnd.random() < m["musgo"]*(1.3 if z < -.6 else 1): return "Pedra_Musgo"
    base = [c for c in PEDRAS if c != "Pedra_Musgo"]
    if m["musgo"] < .2: base += ["Pedra_Clara", "Pedra_Quente"]
    else: base += ["Pedra_Escura"]
    return rnd.choice(base)


def muro(m):
    rnd = Random(m["semente"])
    ox, oz = m["trechos"][0]["inicio"]
    topo = float(m["capa"])                     # z = 0 no platô
    fundo_muro = min(min(t["chao"]["fundo"]) for t in m["trechos"])-m["plato"]-.3
    fiadas, z = [], topo-CAPA
    while z > fundo_muro-.05:
        h = rnd.uniform(*m["fiada"]); fiadas.append((z-h, z)); z -= h
    pilares = [tuple(p["pos"]) for p in m["pilares"]]
    for k, t in enumerate(m["trechos"]):
        a0, u, n, L = eixo(t)
        a = (a0[0]-ox, a0[1]-oz)
        nome = f"Muro_{m['id']}_{t['id']}"
        p, c = Peca(nome), Peca("COL_"+nome)
        pt = lambda s, w=0.0: (a[0]+u[0]*s+n[0]*w, a[1]+u[1]*s+n[1]*w)
        def ret(s0, s1, w0, w1): return [pt(s0, w0), pt(s1, w0), pt(s1, w1), pt(s0, w1)]
        def ccw(q): return q if sum(q[i][0]*q[(i+1) % 4][1]-q[(i+1) % 4][0]*q[i][1] for i in range(4)) > 0 else q[::-1]
        def prisma(q, z0, z1): return f"extrude2d({f([(float(x), float(y)) for x, y in ccw(q)])},{f(float(z0))},{f(float(z1))})"
        s0, s1 = P/2-.008, L-P/2+.008           # entre as faces dos pilares
        # núcleo escuro (junta), em degraus que descem abaixo do terreno dos dois lados
        nn = max(1, round(L/1.2))
        for i in range(nn):
            q0, q1 = L*i/nn, L*(i+1)/nn
            base = chao(t, "fundo", q0-(.35 if i == 0 else 0), q1+(.35 if i == nn-1 else 0))-m["plato"]-.32
            p.add(f"nucleo_{i}", prisma(ret(q0, q1, -E/2+.04, E/2-.04), base, topo-CAPA+.01), "Junta_Musgo")
        # fiadas nas duas faces; o que fica inteiro debaixo da terra não é gerado
        for lado, nf, chave in (("f", n, "fora"), ("d", (-n[0], -n[1]), "dentro")):
            antes = []
            oculta = nf[0]+nf[1] > 0            # virada para o norte ou leste: a câmera fixa não vê
            linhas, pedras = fiadas, m["pedra"]
            if lado == "d" and oculta:          # contra a terra do platô: depois da fiada aparente, blocos duplos
                linhas = fiadas[:1]+[(fiadas[min(i+1, len(fiadas)-1)][0], fiadas[i][1]) for i in range(1, len(fiadas), 2)]
            for i, (z0, z1) in enumerate(linhas):
                if i and lado == "d" and oculta: pedras = (.9, 1.5)
                cs = cortes(s0, s1, *pedras, antes, rnd); antes = cs
                for j, (q0, q1) in enumerate(zip(cs, cs[1:])):
                    if z1 <= chao(t, chave, q0, q1)-m["plato"]-.08: continue
                    w = rnd.uniform(-.022, .008) if m["irregular"] > .01 else rnd.uniform(-.012, .004)
                    p.add(f"pedra_{lado}_{i:02}_{j:02}", pedra(q0+.005, q1-.005, z0+.005, z1-.005, a, u, nf, w, m["irregular"], rnd), cor(m, rnd, z0))
        # capa: lajes com juntas próprias
        cs = cortes(s0-.012, s1+.012, .46, .86, [], rnd)
        for j, (q0, q1) in enumerate(zip(cs, cs[1:])):
            q = ret(q0+.006, q1-.006, -E/2-BAL, E/2+BAL)
            xs, ys = [v[0] for v in q], [v[1] for v in q]
            z1 = topo+rnd.uniform(-.006, .004)
            p.add(f"capa_{j:02}", placa((min(xs)+max(xs))/2, (min(ys)+max(ys))/2, max(xs)-min(xs), max(ys)-min(ys), topo-CAPA, z1, (0, .022)),
                  "Pedra_Musgo" if rnd.random() < m["musgo"]*.6 else rnd.choice(["Pedra_Clara", "Pedra_Quente", "Pedra_Media", "Pedra_Clara"]))
            if rnd.random() < m["musgo"]*1.1:   # tufo de musgo sobre a junta
                x, y = pt(q0, rnd.choice((-1, 1))*rnd.uniform(.08, .27))
                p.add(f"musgo_{j:02}", placa(x, y, rnd.uniform(.09, .20), rnd.uniform(.09, .20), topo-.02, topo+.012, (0, .02)), "Junta_Musgo")
        # pilares que começam neste trecho (o último trecho leva também o do fim)
        pontas = [t["inicio"]]+([t["fim"]] if k == len(m["trechos"])-1 else [])
        for i, q in enumerate(pontas):
            if tuple(q) in pilares: pilar(p, m, t, (q[0]-ox, q[1]-oz), 0 if i == 0 else L, L, fiadas, topo, rnd, i)
        # colisão: uma caixa na linha das faces atuais, de pilar a pilar
        base = chao(t, "fundo", 0, L)-m["plato"]-.3
        c.add("caixa", prisma(ret(-E/2, L+E/2, -E/2, E/2), base, topo), "Colisao")
        p.salvar(); c.salvar()


def pilar(p, m, t, c, s, L, fiadas, topo, rnd, k):
    x, y = c
    lado = P/2+.02
    fundo = chao(t, "fundo", s-lado, s+lado)-m["plato"]-.32
    chao_visto = min(chao(t, "fora", s-lado, s+lado), chao(t, "dentro", s-lado, s+lado), chao(t, "fundo", s-lado, s+lado))-m["plato"]
    p.add(f"nucleo_pilar_{k}", bloco((P-.09, P-.09, topo+.1-fundo), (x, y, fundo)), "Junta_Musgo")
    todas = [(topo-CAPA, topo+.125)]+[(fiadas[min(i+1, len(fiadas)-1)][0], fiadas[i][1]) for i in range(0, len(fiadas), 2)]     # cunhais de duas fiadas
    for i, (z0, z1) in enumerate(todas):
        if z1 <= chao_visto-.08: break
        modo = (i+k) % 4                        # inteiro, dois em x, inteiro, dois em y: amarra as fiadas na quina
        if modo in (0, 2) or i == 0: partes = [(x, y, P, P)]
        else:
            r = rnd.uniform(.46, .54)
            partes = [(x-P/2+P*r/2, y, P*r, P), (x+P*r/2, y, P*(1-r), P)] if modo == 1 else [(x, y-P/2+P*r/2, P, P*r), (x, y+P*r/2, P, P*(1-r))]
        for j, (cx, cy, sx, sy) in enumerate(partes):
            enc = rnd.uniform(0, .012)
            p.add(f"pilar_{k}_{i:02}_{j}", placa(cx, cy, sx-.01-enc, sy-.01-enc, z0+.005, z1-.005, (.016, .016)), cor(m, rnd, z0))
    z = topo+.12
    p.add(f"chapeu_{k}", placa(x, y, P+.10, P+.10, z, z+.075, (0, .028)), "Pedra_Clara" if m["musgo"] < .2 else "Pedra_Quente")
    q = [(x+dx*(P/2-.02), y+dy*(P/2-.02)) for dx, dy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    p.add(f"topo_{k}", f"loft({f([(float(z+.072), q), (float(z+.125), [((vx+3*x)/4, (vy+3*y)/4) for vx, vy in q])])})", "Pedra_Media")


if __name__ == "__main__":
    if "--chao" in sys.argv: medir(sys.argv[sys.argv.index("--chao")+1])
    for m in D["muros"]: muro(m)
