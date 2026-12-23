"""Alturas do terreno sob as escadas (EncostaMina_Terreno, medido em 23/12 antes de qualquer ajuste) e o rebaixo da 238.

Rebaixo, igual ao que o menu do Unity deve aplicar nas amostras do terreno. Só desce:
  sob o lance (|x| <= largura/2 + mureta, 0 <= s <= comprimento): rampa(s) - lances.json["rebaixo"]["escada"]
  depois do topo (até "sobra_topo" além do fim): y do topo - lances.json["rebaixo"]["folga_topo"]
  sob o patamar (contorno alargado de "margem_patamar", uma célula do terreno): y - lances.json["rebaixo"]["patamar"]
"""
import json
from pathlib import Path
import numpy as np

AQUI = Path(__file__).resolve().parent
DADOS = json.loads((AQUI/"lances.json").read_text())


def eixos(l):                           # pé, direção de quem sobe, direita, comprimento
    a, b = np.array(l["pe"])[[0, 2]], np.array(l["topo"])[[0, 2]]
    L = float(np.linalg.norm(b-a)); u = (b-a)/L
    return a, u, np.array([u[1], -u[0]]), L


def dentro(x, z, pts):                  # contorno convexo
    lados = [(q[0]-p[0])*(z-p[1])-(q[1]-p[1])*(x-p[0]) for p, q in zip(pts, pts[1:]+pts[:1])]
    return np.all(np.array(lados) >= 0, 0) | np.all(np.array(lados) <= 0, 0)


def alarga(pts, m):                     # contorno convexo anti-horário afastado m para fora
    P = np.array(pts, float); d = np.roll(P, -1, 0)-P; d /= np.linalg.norm(d, axis=1, keepdims=True)
    n = np.column_stack([d[:, 1], -d[:, 0]]); a = np.roll(n, 1, 0)
    return (P+(a+n)*m/(1+np.sum(a*n, 1))[:, None]).tolist()


class Terreno:
    def __init__(self, h, origem, passo, rebaixado=True):
        self.h, (self.x0, self.z0), (self.dx, self.dz) = np.array(h, float), origem, passo
        if rebaixado: self.rebaixa()

    def rebaixa(self):
        nz, nx = self.h.shape
        X, Z = np.meshgrid(self.x0+np.arange(nx)*self.dx, self.z0+np.arange(nz)*self.dz)
        for l in DADOS["lances"]:
            a, u, r, L = eixos(l)
            s, x = (X-a[0])*u[0]+(Z-a[1])*u[1], (X-a[0])*r[0]+(Z-a[1])*r[1]
            rampa = l["pe"][1]+(l["topo"][1]-l["pe"][1])*s/L
            m = (np.abs(x) <= l["largura"]/2+l["mureta"]) & (s >= 0) & (s <= L)
            self.h[m] = np.minimum(self.h[m], rampa[m]-DADOS["rebaixo"]["escada"])
            m = (np.abs(x) <= l["largura"]/2+l["mureta"]) & (s > L) & (s <= L+DADOS["rebaixo"]["sobra_topo"])
            self.h[m] = np.minimum(self.h[m], l["topo"][1]-DADOS["rebaixo"]["folga_topo"])
            if l.get("soleira"):        # topo sem patamar: o chão em volta da última pedra não passa dela
                k = DADOS["rebaixo"]["soleira"]
                fora = np.maximum(np.maximum(s-L-k["frente"], np.abs(x)-l["largura"]/2-l["mureta"]-k["lado"]), 0)
                m = (s > L) & (fora <= k["fim"])
                self.h[m] = np.minimum(self.h[m], l["topo"][1]-k["folga"]+k["subida"]*fora[m])
        for p in DADOS["patamares"]:
            m = dentro(X, Z, p.get("rebaixo") or alarga(p["contorno"], DADOS["rebaixo"]["margem_patamar"]))
            self.h[m] = np.minimum(self.h[m], p["y"]-DADOS["rebaixo"]["patamar"])

    def altura(self, x, z):             # mesma triangulação da amostragem do Unity
        x, z = np.asarray(x, float), np.asarray(z, float)
        u, v = (x-self.x0)/self.dx, (z-self.z0)/self.dz
        ny, nx = self.h.shape
        i, j = np.clip(np.floor(u).astype(int), 0, nx-2), np.clip(np.floor(v).astype(int), 0, ny-2)
        fu, fv, H = u-i, v-j, self.h
        a, b, c, d = H[j, i], H[j, i+1], H[j+1, i], H[j+1, i+1]
        return np.where(fu >= fv, a+fu*(b-a)+fv*(d-b), a+fv*(c-a)+fu*(d-c))


def carregar(rebaixado=True):
    z = np.load(AQUI/"terreno.npz")
    return Terreno(z["h"], z["origem"], z["passo"], rebaixado)
