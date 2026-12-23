"""Simula a pintura sobre as capturas do jogo da etapa 1, para avaliar antes de aplicar no Unity.

python3 Tools/Paredes239/simular.py [Moura ...]   -> output/Paredes239/Piloto/Simulacao/<Casa>-hoje.png e <Casa>-pintura.png
A captura já traz luz, sombra e filtro de pixels: cada ponto de parede é multiplicado por pintura nova / textura atual.
Não substitui o Play Mode: a luz é a da captura e o relevo do reboco não aparece.
"""
import json
import math
import sys

import numpy as np
from PIL import Image

from pintar import ANDAR, ARTE, CAIMENTO, CASAS, PADRAO, RAIZ, SAIDA, ler_faces

CAPTURAS = RAIZ / "output/Paredes239/Etapa1/Depois"
SEN, COS, Q, ESCALA = .57735, .8165, math.sqrt(.5), 34.287       # câmera isométrica das capturas
# Captura, canto de baixo da quina da frente (aproximado) e texturas atuais do andar de baixo e do de cima.
VISTAS = {
    "Nogueira": ("Casa_Nogueira_192", (455, 374), "reboco_terracota_clara"), "Moura": ("Casa_Moura_186", (433, 353), "reboco_caiado"),
    "Faria": ("Casa_Faria_185", (455, 368), "reboco_rosa_palido"), "Batista": ("Casa_Batista_189", (411, 371), "reboco_ocre"),
    "Neves": ("Casa_Neves_187", (455, 366), "reboco_creme_esverdeado"), "Costa": ("Casa_Costa_190", (433, 353), "reboco_caiado"),
    "Gomes": ("Casa_Gomes_176", (434, 355), "reboco_pedra_aparente", "reboco_creme_gasto"), "Marcal_Artur": ("Casa_Marcal_173", (455, 373), "reboco_caiado"),
    "Marcal_Raul": ("Casa_Marcal_Raul_194", (434, 356), "reboco_creme_manchado"), "Pires": ("B2_Modular_158", (416, 305), "reboco_creme_uniforme"),
    "Seixas": ("Casa_Seixas_193", (434, 356), "reboco_pedra_aparente", "reboco_creme_uniforme"),
}
DESENHO = ("reboco_pedra_aparente", "reboco_creme_gasto", "reboco_creme_manchado")       # têm desenho próprio, que precisa sair


def lin(c): return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055)**2.4)
def srgb(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.clip(c, 0, None)**(1 / 2.4) - .055)


def media(nome):
    p = ARTE / f"PaletaCasas195/Texturas/{nome}.png"
    if not p.exists(): p = ARTE / f"B2Modular158/Materiais/{nome}.png"
    return lin(np.array(Image.open(p).convert("RGB")) / 255.).reshape(-1, 3).mean(0)


def suave(m, r):
    """Média móvel separável, com raio em pixels."""
    k = np.ones(2 * r + 1) / (2 * r + 1)
    for eixo in (0, 1):
        for _ in range(2): m = np.apply_along_axis(lambda v: np.convolve(np.pad(v, r, "edge"), k, "valid"), eixo, m)
    return m


class Vista:
    def __init__(self, nome):
        self.casa = {**PADRAO, **CASAS[nome]}
        arq, self.canto, *self.tex = VISTAS[nome]
        self.cap = np.array(Image.open(CAPTURAS / f"{arq}.png").convert("RGB")).astype(float)
        f = ler_faces(self.casa["pasta"], np.random.default_rng(0), self.casa["andares"])
        # Esquerda e direita na tela, com a distância medida a partir da quina da frente.
        a, b = ("esquerda", "fachada") if self.casa["giro"] == 0 else ("fachada", "direita")
        self.lados = [(f[a], -1), (f[b], 1)]

    def medir(self, face, lado, X, Y, canto):
        a, b = (X - canto[0]) / ESCALA, (canto[1] - Y) / ESCALA
        d = lado * a / Q
        return d, (b - d * Q * SEN) / COS

    def parede(self, face, lado, d, z, folga=0.):
        """Pontos de parede à vista: dentro da face e fora das quinas, janelas abertas, peitoris e portas."""
        L = face.larg; topo = self.casa["andares"] * ANDAR + (np.minimum(d, L - d) * CAIMENTO - .10 if face.empena else -.12)
        m = (d > .31) & (d < L - .31) & (z > .02) & (z < topo)
        u = (lambda c: c) if lado > 0 else (lambda c: L - c)
        for u0, z0 in face.janelas:
            c = u(u0); h = z - z0
            m &= ~((np.abs(d - c) < .56 + folga) & (h > -.10) & (h < 1.13))                                      # vão, peitoril e verga
            m &= ~((np.abs(d - c) < .86 + folga) & (h > -.10 - folga) & (h < 1.06 + folga))                                    # venezianas
            for lado_folha in (-.45, .45):                                                                             # folhas de vidro abertas para fora
                t = d - (c + lado_folha); m &= ~((t > -.05 - folga) & (t < .42 + folga) & (h + t > -.08) & (h + t < 1.08))
        for u0, z0 in face.portas:
            m &= ~((np.abs(d - u(u0)) < .74 + folga) & (z > z0 - .05) & (z < z0 + 2.34))
        return m

    def cor_base(self, sel):
        c = self.cap[sel]
        return np.median(c, 0) if len(c) else np.zeros(3)

    def semelhante(self, c, ref, tol):
        k = (c @ ref) / max(1, ref @ ref)
        quente = (c[..., 0] - c[..., 2]) - k * (ref[0] - ref[2])          # postes e varandas de madeira puxam para o vermelho
        return (k > .70) & (k < 1.22) & (np.abs(c - k[..., None] * ref).max(-1) < tol) & (np.abs(quente) < (11 if ref[2] >= ref[0] - 4 else 22))

    def calibrar(self):
        H, W = self.cap.shape[:2]; x0, y0 = self.canto
        xs, ys = np.arange(max(0, x0 - 200), min(W, x0 + 200)), np.arange(max(0, y0 - 330), min(H, y0 + 12))
        X, Y = np.meshgrid(xs + .5, ys + .5); C = self.cap[np.ix_(ys, xs)]
        liso = np.abs(np.diff(C, axis=1, append=C[:, -1:])).max(-1) + np.abs(np.diff(C, axis=0, append=C[-1:])).max(-1)
        def nota(canto):
            soma = n = 0
            for f, lado in self.lados:
                d, z = self.medir(f, lado, X, Y, canto); m = self.parede(f, lado, d, z)
                for baixo in (True, False):
                    s = m & ((z < ANDAR) == baixo)
                    if s.sum() < 50: continue
                    ref = np.median(C[s], 0); soma += (np.abs(C[s] - ref).max(-1) < 16).sum(); n += s.sum()
            return soma / n
        melhor, passo = (nota(self.canto), tuple(map(float, self.canto))), 4.
        while passo > .2:
            c = melhor[1]
            melhor = max((nota((c[0] + i * passo, c[1] + j * passo)), (c[0] + i * passo, c[1] + j * passo)) for i in range(-2, 3) for j in range(-2, 3))
            passo /= 2.
        self.canto = melhor[1]
        return melhor

    def aplicar(self, pintura, dados):
        H, W = self.cap.shape[:2]; yy, xx = np.mgrid[0:H, 0:W]; saida = lin(self.cap / 255.); N = 4; mudou = 0
        tl = lin(np.array(pintura.convert("RGB")) / 255.)
        guia = {}                                                  # cor da parede livre, para achar a mesma cor atrás de varanda e postes
        for f, lado in sorted(self.lados, key=lambda q: q[0].nome == "fachada"):
            g = dados["faces"][f.nome]; soma = np.zeros((H, W, 3)); n = np.zeros((H, W))
            for i in range(N):
                for j in range(N):
                    d, z = self.medir(f, lado, xx + (i + .5) / N, yy + (j + .5) / N, self.canto)
                    m = (d > 0) & (d < f.larg) & (z > -.05) & (z < self.casa["andares"] * ANDAR + (np.minimum(d, f.larg - d) * CAIMENTO if f.empena else 0))
                    u = d if lado > 0 else f.larg - d
                    c = np.clip((u * 32).astype(int), 0, g["w"] - 1) + g["x"]; r = np.clip((g["h"] - z * 32).astype(int), 0, g["h"] - 1) + g["y"]
                    soma[m] += tl[r[m], c[m]]; n[m] += 1
            d, z = self.medir(f, lado, xx + .5, yy + .5, self.canto); certo = self.parede(f, lado, d, z, .02); dentro = n == N * N
            for k, tex in enumerate(self.tex):
                s = dentro & ((z < ANDAR) if len(self.tex) == 2 and k == 0 else (z >= ANDAR) if len(self.tex) == 2 else True)
                if (s & certo).sum() < 30: continue
                perto = s & certo & (np.abs(self.cap - guia.get(k, self.cap)).max(-1) < 26)
                ref = self.cor_base(perto if perto.sum() > 200 else s & certo); guia.setdefault(k, ref); desenho = tex in DESENHO
                # Fora da área certa (dentes das quinas, frestas entre folhas) só entra o que tem a cor exata da parede.
                m = s & np.where(certo, self.semelhante(self.cap, ref, 17 if desenho else 11), np.abs(self.cap - ref).max(-1) < (5 if tex != "reboco_pedra_aparente" else 0))
                base = lin(self.cap / 255.)
                if desenho:                                       # tira o desenho antigo e guarda só a luz
                    peso = suave(m.astype(float), 5) + 1e-6
                    luz = np.stack([suave(base[..., q] * m, 5) for q in range(3)], -1) / peso[..., None]
                    base = np.where(m[..., None], luz, base)
                saida[m] = base[m] * (soma[m] / n[m][:, None]) / media(tex); mudou += m.sum()
        return Image.fromarray((np.clip(srgb(saida), 0, 1) * 255).round().astype(np.uint8)), mudou


def simular(nome):
    v = Vista(nome); nota, canto = v.calibrar()
    img, n = v.aplicar(Image.open(SAIDA / f"{nome}.png"), json.loads((SAIDA / f"{nome}.json").read_text()))
    x, y = round(canto[0]), round(canto[1]); alto = 355 if v.casa["andares"] == 2 else 250
    caixa = (max(0, x - 200), max(0, y - alto), min(867, x + 200), min(415, y + 38))
    (SAIDA / "Simulacao").mkdir(exist_ok=True)
    Image.fromarray(v.cap.astype(np.uint8)).crop(caixa).save(SAIDA / "Simulacao" / f"{nome}-hoje.png")
    img.crop(caixa).save(SAIDA / "Simulacao" / f"{nome}-pintura.png")
    print(f"{nome}: encaixe {nota:.2f}, quina em ({canto[0]:.1f}, {canto[1]:.1f}), {n} pontos de parede")


if __name__ == "__main__":
    for nome in sys.argv[1:] or CASAS: simular(nome)
