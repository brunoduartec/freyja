# Ruína da entrada da mina

**Branch** `179-ruina-mina`, a partir da `main` local

**Data** 09/12/2026

**Estado** Rascunho, aguardando aprovação.

## Objetivo

Construir na ilha v3 a ruína que guarda a entrada da mina, seguindo a página 21
de `plantas-freyja.pdf` (dados em `planta.md`): muros de pedra sem telhado,
escombros e a porta pregada da mina, no mesmo fluxo das entregas 176 a 178.

## Observado

- GDD: no dia 1, o caso padrão leva o jogador a visitar a ruína da encosta.
- Na v3 a ruína é um bloco provisório no lote "Ruína (entrada da mina)", em
  (3; 42,5), de 10 × 7 m.
- Página 21: base 7,2 × 5,4 m, sem telhado, muros de 1 a 2 m. Cinco trechos de
  muro, com um vão de 1,5 m na fachada (x 2,5–4,0). O canto do fundo à direita
  fica aberto: o muro de fundo para em x 5,2 e o da direita em y 3,0. Lá fica a
  porta pregada da mina (objeto de missão).
- Página 22: a mina (túnel de 30,6 m até a ilhota) é outra entrega.
- A biblioteca de interiores tem lareira compacta, painel de ferramentas,
  contenção com porta, piso e cantos de pedra, mas não tem muro arruinado,
  entulho nem tábuas pregadas.

## Requisitos

- **RF-001** Reaproveitar o que existe (lareira, painel de ferramentas,
  contenção com porta, peças de pedra). Modelar só o que faltar: trechos de
  muro de pedra com topo irregular (1 a 2 m), monte de entulho com vigas,
  bancada de ferramentas de mineração e tábuas pregadas na porta. Registrar
  em `pecas.md`.
- **RF-002** Prefab `Ruina_179` no lote da ruína, com a fachada para o
  caminho de chegada. O bloco provisório fica desativado, com troca pelo menu
  e a escolha gravada no `layout.json`.
- **RF-003** Muros, lareira, entulho e ferramentas bloqueiam a passagem. A
  porta pregada fica fechada, com colisão e sem interação.
- **RF-004** Sem telhado e sem luz de janela. Sem luz própria à noite, a não
  ser que a ruína fique escura demais para a foto; nesse caso, uma lanterna
  caída no chão.

## Cenários e aceite

1. **Chegada**: do caminho, vê-se a ruína com o vão da fachada.
2. **Interior**: entrar pelo vão, circular entre os muros, a lareira caída, o
   entulho e as ferramentas, chegar à porta pregada (que barra) e sair.
3. **Planta**: a vista de cima coincide com a página 21, com tolerância de
   0,5 m.

## Critérios de sucesso

- **SC-001** Nenhum FBX ou material repete um que já existe.
- **SC-002** No Play Mode, o cenário 2 passa a pé, sem travar, cair ou
  atravessar geometria; a porta pregada barra.
- **SC-003** Imagens da câmera do jogo: chegada de dia, interior com a porta
  pregada, ferramentas e lareira, e a ruína ao entardecer ou à noite.
- **SC-004** Compilação e Console sem erros novos. Na ilha atual nada muda.
- **SC-005** Medidores de uso lidos no início e no fim. No início da spec:
  39% (5 h) e 48% (semanal).

## Fora desta entrega

A mina da página 22, a abertura da porta, pistas e interações.

## Riscos

- **Terreno em encosta:** a ruína fica num patamar da encosta. Se o desnível
  do lote não comportar a base, ajusto o patamar no `layout.json`, como na
  175, e registro.
- **Dependência:** a 178 (salão) ainda aguarda avaliação; esta branch parte da
  main sem ela. As duas mexem no menu e no `layout.json`; resolvo isso no merge.
