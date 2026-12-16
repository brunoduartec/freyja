# Píer e galpão modulares com a porta de frente

**Branch** `171-pier-galpao-modular`

**Data** 08/12/2026

**Estado** Aprovada em 08/12/2026. Validada em 08/12/2026. Substitui o cais na cena principal

## Objetivo

Repetir com o píer e o galpão o exercício modular feito na casa B2 (158):
levar as peças ao Unity, montar o conjunto e avaliá-lo no lugar do cais.
O galpão passa a ter a porta voltada para a frente, preparando uma entrega
posterior que reproduza a ilustração
[Registro do cais](../../../docs/design/ilustracoes-interface/03-inspecao.png).

## Ponto de partida observado

- Fonte: `Source/Blender/Interiores152/BibliotecaInterioresFreyja.blend`,
  cenas `16 Cais, píer e galpão · 11` e `Interior 11 · Galpão do cais`.
- Galpão de 3,6 × 3,6 m, paredes de 2,6 m, sobre deque de módulos de 1,8 m.
- Hoje a porta dupla fica sob a empena, de lado para o braço do píer. As
  janelas ficam na parede lateral.
- A prova interna tem só duas paredes, sem porta, janela ou cobertura.

## Mudança de layout (proposta a confirmar)

"Porta voltada para a frente" é lido como: a empena com a porta fica de
frente para o braço do píer, de modo que quem chega por ele vê a porta.

```text
 vista de cima, antes                vista de cima, depois

          ┌────────┐                          ┌────────┐
          │ galpão │                          │        │ ← porta
 ═══──────┤        │                 ═══────  │ galpão │
  braço   └──porta─┘                  braço   │        │ ← janela
                                              └────────┘
```

A parede da frente usa um painel de janela e um painel com porta dupla.
Visto de dentro, a janela fica à esquerda e a porta à direita, como na
ilustração.

## Cenários e aceite

### P1 — Montar com a porta de frente

No Blender, o conjunto aparece montado com a nova orientação, usando apenas
peças da biblioteca. Quem revisa recebe uma vista geral e uma vista de
dentro, da mesa de registro em direção à porta aberta.

### P2 — Chegar e entrar no jogo

Na cena principal, o jogador percorre o píer, vê a porta de frente, entra,
chega à mesa com o caderno de chegadas, sai e volta ao caminho da vila.

### P3 — Comparar e restaurar

Quem revisa alterna entre o cais atual e o modular e confere os dois pelo
mesmo percurso. O cais atual continua ativo por padrão.

## Requisitos

- **RF-001** Montar no Blender, pelo MCP (pedido de 08/12/2026), em
  `Source/Blender/CaisModular171/`, preservando a biblioteca.
- **RF-002** Exportar as peças em FBX individuais, com materiais, e montar
  um prefab do conjunto em `Freyja/Assets/_Project/`, no formato da B2.
- **RF-003** Fechar o galpão: quatro paredes, cobertura, porta, janela da
  frente, piso, mesa de registro com caderno e o mobiliário da prova 11.
- **RF-004** Colocar a mesa de registro de forma que uma câmera atrás do
  caderno enquadre janela e porta aberta.
- **RF-005** Configurar colisões: deque e piso transitáveis, paredes e
  porta fechada bloqueando, guarda-corpos limitando a queda.
- **RF-006** Instalar o conjunto em `Ilha_Principal.unity` de forma
  reversível, preservando o ponto de pesca, os barcos e as referências de
  moradores do cais, reposicionados quando o layout novo exigir.

- **RF-007** O braço do píer comporta os dois barcos atracados ao lado
  (4,8 m e 3,6 m), com folga entre cascos e estacas (pedido de 08/12/2026).

## Critérios de sucesso

- **SC-001** A vista de dentro mostra, no mesmo quadro, caderno, janela à
  esquerda e porta aberta à direita, com água ou deque além dela.
- **SC-002** Em Play Mode, o percurso de P2 é concluído de ida e volta, com
  o protagonista de 1,80 m, sem travar nem atravessar geometria.
- **SC-003** Compilação e Console sem erros novos da integração.
- **SC-004** Restaurado o cais anterior, a cena volta ao estado de partida.

## Revisão de 08/12/2026

Pedido após ver a primeira instalação: o conjunto estava ao contrário e
deve substituir o cais existente. Passa a valer:

- galpão em terra, no lugar do anterior, e braço avançando no mar;
- porta voltada para o braço, de frente para quem desembarca;
- cais modular ativo na cena salva; as peças antigas ficam desativadas;
- substitui P3 e a frase "o cais atual continua ativo por padrão".

**Decisão (08/12/2026):** a porta permanece voltada para a ponte. A vista da
mesa mostra ponte e mar; a vila da ilustração do registro fica para a
composição da tela de inspeção, em entrega posterior.

## Fora desta entrega

A tela de inspeção "Registro do cais" (painel, texto, botão), o filtro de
pixels da ilustração e o barco e a vila ao fundo compostos para o
enquadramento.

## Divergências e riscos

- A ilustração mostra paredes claras de alvenaria com vigas escuras. As
  peças atuais são de tábuas. Esta entrega mantém a madeira.
- A ilustração sugere um ambiente maior que 3,6 × 3,6 m. Se o
  enquadramento ou a câmera do jogo não couberem, registrar e propor a
  ampliação em módulos de 1,8 m antes de aplicá-la.
- O deque modular pode não coincidir com o lote do cais atual. Ajustar a
  combinação de módulos, sem mudar a escala, e registrar a diferença.
- A pasta `docs/design/ilustracoes-interface/` ainda não está no Git.
