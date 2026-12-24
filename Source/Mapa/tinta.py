"""Desenha a ilha a tinta para o mapa do caderno (spec 241, etapa 3).

Uso: no Unity, menu Freyja/Mapa/Exportar camadas do desenho; depois
    python3 Source/Mapa/tinta.py
Lê Freyja/Temp/MapaDaIlha e grava Mapa_Ilha.png e Mapa_Ilhota.png em Resources/IslandUI.
A imagem é branca e a tinta fica na transparência: o jogo escolhe a cor.
"""
import sys
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

RAIZ = Path(__file__).resolve().parents[2]
CAMADAS = RAIZ / "Freyja/Temp/MapaDaIlha"
SAIDA = RAIZ / "Freyja/Assets/_Project/Resources/IslandUI"
LARGURA = 2048
CASA, CAIS, BARCO, ESCADA, MURO, ARVORE, ARBUSTO = 2, 3, 4, 5, 6, 7, 8
NORTE_DA_ILHOTA = 76.0  # daqui para o norte só existe a ilhota de Joaquim
sorteio = np.random.default_rng(241)


def ler():
    v = [float(n) for n in (CAMADAS / "vista.txt").read_text().split()]
    larg, alt = int(v[0]), int(v[1])
    camadas = [np.fromfile(CAMADAS / f"camada{i}.raw", np.float32).reshape(alt, larg, 4)[::-1] for i in (0, 1)]
    chao = np.fromfile(CAMADAS / "chao.raw", np.uint8).reshape(int(v[14]), int(v[13]), int(v[15])) / 255.0
    alturas = np.fromfile(CAMADAS / "alturas.raw", np.float32).reshape(int(v[16]), int(v[16]))
    return v, camadas[0], camadas[1], chao.astype(np.float32), alturas


def mudar(imagem, larg, alt, modo=Image.BILINEAR):
    return np.asarray(Image.fromarray(imagem.astype(np.float32)).resize((larg, alt), modo))


def borrar(imagem, raio):
    """Três médias móveis: perto de uma gaussiana, sem depender de scipy."""
    if raio >= 12:
        alt, larg = imagem.shape
        return mudar(borrar(mudar(imagem, larg // 4, alt // 4, Image.BOX), raio / 4), larg, alt)
    r = max(1, int(round(raio * 0.6)))
    for _ in range(3):
        for eixo in (0, 1):
            borda = [(0, 0), (0, 0)]
            borda[eixo] = (r + 1, r)
            soma = np.cumsum(np.pad(imagem, borda, mode="edge"), axis=eixo, dtype=np.float64)
            n = imagem.shape[eixo]
            imagem = ((np.take(soma, np.arange(2 * r + 1, 2 * r + 1 + n), eixo) - np.take(soma, np.arange(n), eixo)) / (2 * r + 1)).astype(np.float32)
    return imagem


def ruido(forma, raio):
    if raio >= 6:
        return mudar(ruido((forma[0] // 4, forma[1] // 4), raio / 4), forma[1], forma[0])
    n = borrar(sorteio.standard_normal(forma).astype(np.float32), raio)
    return (n - n.mean()) / n.std()


def degrau(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def crescer(mascara, passos):
    m = mascara.copy()
    for _ in range(passos):
        n = m.copy()
        n[1:] |= m[:-1]; n[:-1] |= m[1:]; n[:, 1:] |= m[:, :-1]; n[:, :-1] |= m[:, 1:]
        m = n
    return m


def riscar(dx, dy, comprimento, grao, semente):
    """Riscos ao longo de um campo de direções: espalha um grão na direção de cada ponto (0 a 1, por posto)."""
    alt, larg = dx.shape
    base = borrar(np.random.default_rng(semente).standard_normal((alt, larg), np.float32), grao)
    soma = base.copy()
    y0, x0 = np.mgrid[0:alt, 0:larg].astype(np.float32)
    for sinal in (1, -1):
        x, y = x0.copy(), y0.copy()
        for _ in range(comprimento // 2):
            i = np.clip(y, 0, alt - 1).astype(np.int32), np.clip(x, 0, larg - 1).astype(np.int32)
            x += sinal * dx[i] * 2
            y += sinal * dy[i] * 2
            i = np.clip(y, 0, alt - 1).astype(np.int32), np.clip(x, 0, larg - 1).astype(np.int32)
            soma += base[i]
    soma = soma / borrar(np.abs(soma), 24)
    amostra = np.sort(soma[::7, ::7].ravel())
    return np.searchsorted(amostra, soma).astype(np.float32) / amostra.size


def tinta_por_tom(riscos, tom, suave=0.09):
    return degrau(1 - tom, 1 - tom + suave, riscos) * (tom > 0.01)


def main():
    v, superficie, distancia, chao, alturas = ler()
    alt, larg = superficie.shape[:2]
    px = larg / v[2]
    ang, giro = np.radians(v[7]), np.radians(v[8])
    direita = np.array([np.cos(giro), 0, -np.sin(giro)])
    frente = np.array([np.sin(giro) * np.cos(ang), -np.sin(ang), np.cos(giro) * np.cos(ang)])
    cima = np.cross(frente, direita)
    meio = np.array(v[4:7])

    # Mão trêmula: a cena inteira é lida com um desvio de até 2 pontos.
    y, x = np.mgrid[0:alt, 0:larg].astype(np.float32)
    ix = np.clip(x + ruido((alt, larg), 9) * 0.8, 0, larg - 1).astype(np.int32)
    iy = np.clip(y + ruido((alt, larg), 9) * 0.8, 0, alt - 1).astype(np.int32)
    superficie, distancia = superficie[iy, ix], distancia[iy, ix]
    tipo = np.round(superficie[..., 3]).astype(np.int8)
    normal = superficie[..., :3]
    fundo, objeto = distancia[..., 0], distancia[..., 1]
    tela_x = (x + 0.5) / px - v[2] / 2 + meio @ direita
    tela_y = v[3] / 2 - (y + 0.5) / px + meio @ cima
    mundo = [tela_x * direita[e] + tela_y * cima[e] + fundo * frente[e] for e in range(3)]

    agua = (tipo == 0) | (mundo[1] < 0.02)
    terra = ~agua
    relevo = terra & (tipo == 1)
    construido = terra & (tipo >= CASA) & (tipo <= MURO)
    folha = terra & ((tipo == ARVORE) | (tipo == ARBUSTO))
    tinta = np.zeros((alt, larg), np.float32)
    pressao = 0.86 + 0.14 * np.clip(ruido((alt, larg), 26), -1.5, 1.5)

    # Luz da esquerda e de cima, como quem desenha com a mão direita.
    luz = -0.62 * direita + 0.70 * cima - 0.36 * frente
    luz /= np.linalg.norm(luz)
    claro = np.clip(normal @ luz.astype(np.float32), 0, 1)

    # --- relevo: riscos descem a encosta, mais fechados na escarpa e na sombra
    ladeira = np.sqrt(np.clip(1 - normal[..., 1] ** 2, 0, 1))
    desce = np.stack([normal[..., 0] * normal[..., 1], -(ladeira ** 2), normal[..., 2] * normal[..., 1]], -1)
    dx, dy = desce @ direita.astype(np.float32), -(desce @ cima.astype(np.float32))
    dx, dy = borrar(np.where(relevo, dx, 0), 5), borrar(np.where(relevo, dy, 1e-3), 5)
    tam = np.hypot(dx, dy) + 1e-6
    gira = ruido((alt, larg), 7) * 1.9
    ondula = np.sin(x / 90 + ruido((alt, larg), 60)) * 0.05
    cheia = np.ones((alt, larg), np.float32)
    with ThreadPoolExecutor() as mesa:
        encosta, deitado, rabisco, onda = [tarefa.result() for tarefa in (
            mesa.submit(riscar, dx / tam, dy / tam, 30, 0.9, 1), mesa.submit(riscar, cheia * 0.96, cheia * 0.28, 26, 1.0, 2),
            mesa.submit(riscar, np.cos(gira), np.sin(gira), 14, 1.0, 3), mesa.submit(riscar, cheia, ondula, 110, 1.1, 4))]
    tom = degrau(0.30, 0.72, ladeira) * (0.15 + 0.40 * (1 - claro)) + 0.05 * degrau(0.16, 0.3, ladeira)
    tinta = np.maximum(tinta, relevo * tinta_por_tom(encosta, borrar(tom, 4)) * 0.80)

    # --- chão pintado: caminhos ficam em branco com a beira riscada; areia é pontilhada; grama ganha tufos
    lin = np.clip((mundo[2] - v[10]) / v[12] * chao.shape[0], 0, chao.shape[0] - 1).astype(np.int32)
    col = np.clip((mundo[0] - v[9]) / v[11] * chao.shape[1], 0, chao.shape[1] - 1).astype(np.int32)
    peso = chao[lin, col]
    caminho = borrar(np.where(relevo, peso[..., 2] + peso[..., 3], 0), 3)
    areia = np.where(relevo, peso[..., 1], 0)
    beira = np.hypot(*np.gradient(caminho))
    linha = np.clip(1 - np.abs(caminho - 0.5) / np.maximum(beira * 1.6, 1e-4), 0, 1) * (beira > 0.012)
    quebra = degrau(-1.1, -0.5, ruido((alt, larg), 14))
    tinta = np.maximum(tinta, relevo * linha * quebra * 0.85)

    livre = relevo & (caminho < 0.15) & (ladeira < 0.42)
    pontos = np.zeros((alt, larg), np.float32)
    grade = sorteio.random((alt, larg))
    pontos[(grade < 0.0032) & relevo & (areia > 0.5)] = 1
    tinta = np.maximum(tinta, np.clip(borrar(pontos, 1.4) * 9, 0, 1) * 0.65)
    tufo = np.zeros((alt, larg), np.float32)
    ys, xs = np.nonzero((grade > 1 - 0.00042) & livre & (areia < 0.3))
    for cy, cx in zip(ys, xs):
        for inclina in (-0.55, 0.0, 0.5):
            for passo in range(int(sorteio.integers(7, 12))):
                a, b = cy - passo, int(cx + inclina * passo)
                if 0 <= a and 0 <= b < larg - 1:
                    tufo[a, b:b + 1 + (passo < 4)] = 1
    tinta = np.maximum(tinta, tufo * livre * 0.62)

    # --- construções: telha no telhado, risco inclinado na parede da sombra
    telhado = construido & (tipo == CASA) & (normal[..., 1] > 0.45) & (normal[..., 1] < 0.97)
    # Cada água do telhado tem uma direção só: a telha modelada não pode entortar o risco.
    giro_telha = np.arctan2(borrar(np.where(telhado, normal[..., 0], 0), 9), borrar(np.where(telhado, normal[..., 2], 0), 9))
    giro_telha = np.round(giro_telha / (np.pi / 12)) * (np.pi / 12)
    fileira = mundo[0] * np.cos(giro_telha) - mundo[2] * np.sin(giro_telha)
    risco = np.abs(((fileira / 0.95) % 1) - 0.5) * 2
    tinta = np.maximum(tinta, telhado * degrau(0.70, 0.90, risco) * (0.45 + 0.35 * (1 - claro)))
    parede = construido & (tipo != MURO) & (tipo != ESCADA) & (normal[..., 1] < 0.45)
    lado = normal @ direita.astype(np.float32)
    inclinado = np.abs((((x + y * 0.62) / 8.2 + ruido((alt, larg), 30) * 0.05) % 1) - 0.5) * 2
    tinta = np.maximum(tinta, (parede & (lado > 0.2)) * degrau(0.60, 0.84, inclinado) * 0.62)

    # Degrau é um risco por altura; muro tem pedras desencontradas.
    altura = mundo[1] + ruido((alt, larg), 12) * 0.03
    pisada = np.abs(((altura / 0.62) % 1) - 0.5) * 2
    tinta = np.maximum(tinta, (construido & (tipo == ESCADA)) * degrau(0.45, 0.8, pisada) * 0.7)
    muro = construido & (tipo == MURO) & (normal[..., 1] < 0.6)
    ao_longo = np.where(np.abs(normal[..., 0]) > np.abs(normal[..., 2]), mundo[2], mundo[0])
    fiada = np.floor(altura / 0.85)
    junta = np.maximum(degrau(0.76, 0.94, np.abs(((altura / 0.85) % 1) - 0.5) * 2),
                       degrau(0.86, 0.97, np.abs(((ao_longo / 1.7 + fiada * 0.5) % 1) - 0.5) * 2))
    tinta = np.maximum(tinta, muro * junta * (0.45 + 0.3 * (lado > 0.2)))

    # Sombra curta à direita do que tem altura.
    alto = construido | folha
    sombra = np.zeros((alt, larg), bool)
    for passo in range(3, 25, 3):
        d = np.zeros_like(alto)
        d[passo // 4:, passo:] = alto[:alt - passo // 4, :larg - passo]
        sombra |= d
    sombra &= relevo & (np.abs(borrar(np.where(alto, 1.0, 0.0).astype(np.float32), 16)) > 0.02)
    tinta = np.maximum(tinta, sombra * tinta_por_tom(deitado, np.full_like(tinta, 0.46)) * 0.72)

    # --- árvores: copa clara à esquerda, rabisco fechado à direita e embaixo
    copa = borrar(np.where(folha, claro, 0), 5) / np.maximum(borrar(folha.astype(np.float32), 5), 1e-3)
    tinta = np.maximum(tinta, folha * tinta_por_tom(rabisco, 0.14 + 0.44 * (1 - degrau(0.25, 0.75, copa))) * 0.85)

    # --- contornos
    def vizinho(a, dy_, dx_):
        return np.roll(np.roll(a, dy_, 0), dx_, 1)
    silhueta = np.zeros((alt, larg), bool)
    quina = np.zeros((alt, larg), bool)
    for passo in ((0, 1), (1, 0), (0, -1), (-1, 0)):
        salto = vizinho(fundo, *passo) - fundo
        outro = vizinho(tipo, *passo)
        limite = np.where(folha, 0.9, np.where(relevo, 1.4, 0.35))
        silhueta |= terra & (tipo > 0) & (salto > limite) & (outro > 0)
        silhueta |= terra & (outro == 0)
        fechado = np.einsum("...i,...i->...", normal, np.roll(np.roll(normal, passo[0], 0), passo[1], 1)) < 0.80
        quina |= construido & ~telhado & (tipo != ESCADA) & (tipo != MURO) & (outro == tipo) & fechado & (np.abs(salto) < 0.5)
        quina |= construido & (tipo == CASA) & (outro == 1)
    margem = np.zeros((alt, larg), bool)
    for passo in ((0, 1), (1, 0), (0, -1), (-1, 0)):
        margem |= terra & vizinho(agua, *passo)
    # Miudeza demais numa área pequena vira mancha: afina onde as quinas se amontoam.
    cheio = borrar(quina.astype(np.float32), 5)
    traco = np.clip(borrar(silhueta.astype(np.float32), 1) * 2.6, 0, 1) * 0.92
    fino = np.clip(borrar(quina.astype(np.float32), 1) * 1.9, 0, 1) * (0.78 - np.where(tipo == CAIS, 0.6, 0.45) * degrau(0.2, 0.5, cheio))
    costa = np.clip(borrar(crescer(margem, 1).astype(np.float32), 1) * 1.7, 0, 1) * 0.95
    tinta = np.maximum.reduce([tinta, traco, fino, costa])

    # --- mar: riscos deitados que se abrem ao se afastar da costa
    ate_o_mar = -(tela_x * direita[1] + tela_y * cima[1]) / frente[1]
    mar = [tela_x * direita[e] + tela_y * cima[e] + ate_o_mar * frente[e] for e in (0, 2)]
    lado_a = np.clip((mar[0] - v[9]) / v[11] * (alturas.shape[1] - 1), 0, alturas.shape[1] - 1).astype(np.int32)
    lado_b = np.clip((mar[1] - v[10]) / v[12] * (alturas.shape[0] - 1), 0, alturas.shape[0] - 1).astype(np.int32)
    fundura = np.clip(-alturas[lado_b, lado_a], 0, 20)
    print("fundura do mar no desenho: %.1f a %.1f m" % (fundura[agua].min(), fundura[agua].max()))
    raso = np.exp(-fundura / 2.6) * 0.40 + 0.03 * (fundura < 9)
    # O mar se apaga antes da margem da folha, em pontas desiguais.
    folga = np.minimum(np.minimum(x, larg - x) / larg, np.minimum(y, alt - y) / alt) + ruido((alt, larg), 40) * 0.008
    raso = raso * degrau(0.012, 0.075, folga)
    tinta = np.maximum(tinta, agua * tinta_por_tom(onda, borrar(raso.astype(np.float32), 5), 0.05) * 0.72)

    tinta = np.clip(tinta * pressao, 0, 1)
    ilhota = terra & (mundo[2] > NORTE_DA_ILHOTA)
    dela = ilhota | (agua & (mar[1] > NORTE_DA_ILHOTA - 4))
    for nome, onde in (("Mapa_Ilha", ~dela), ("Mapa_Ilhota", dela)):
        gravar(nome, np.where(onde, tinta, 0))
    ys, xs = np.nonzero(terra & ~ilhota)
    print("ilha em x %.3f–%.3f, y %.3f–%.3f do desenho" % (xs.min() / larg, xs.max() / larg, 1 - ys.max() / alt, 1 - ys.min() / alt))
    ys, xs = np.nonzero(ilhota)
    print("ilhota em x %.3f–%.3f, y %.3f–%.3f" % (xs.min() / larg, xs.max() / larg, 1 - ys.max() / alt, 1 - ys.min() / alt))


def gravar(nome, tinta):
    alt, larg = tinta.shape
    menor = np.asarray(Image.fromarray((tinta * 255).astype(np.uint8)).resize((LARGURA, LARGURA * alt // larg), Image.BOX)) / 255
    # O jogo mistura cores em espaço linear, que clareia o traço fino: a transparência já sai compensada.
    papel, azul = 229 / 255, 76 / 255
    menor = (papel ** 2.2 - (papel + (azul - papel) * menor) ** 2.2) / (papel ** 2.2 - azul ** 2.2)
    menor = Image.fromarray((menor * 255).round().astype(np.uint8))
    final = Image.merge("LA", (Image.new("L", menor.size, 255), menor))
    SAIDA.mkdir(parents=True, exist_ok=True)
    final.save(SAIDA / f"{nome}.png", optimize=True)


if __name__ == "__main__":
    sys.exit(main())
