# Lore de Freyja

Esta pasta contém uma proposta editorial de novela curta para Freyja. O `GDD.md` continua sendo a fonte das decisões do jogo; nada nesta Lore altera o cânone antes de aprovação. A referência de processo é o modelo **Arreal – Snowflake**, adaptado para expandir a narrativa em etapas cumulativas.

## Ordem Snowflake

0. `snowflake/00_brainstorms.json` — para cada decisão inventada, registrar ideias em ordem estável; descartar as duas primeiras com motivo específico; selecionar uma candidata posterior como proposta.
1. `01_resumo.json` — uma frase que apresenta protagonista, conflito, urgência e possível resolução.
2. `02_estrutura.json` — expande a frase em cenário, arranque, três picos dramáticos e final.
3. `03_personagens.json` — apresenta o elenco e os arcos resumidos.
4. `04_sinopse_uma_pagina.json` — transforma cada movimento da estrutura em um parágrafo.
5. `05_sinopses_personagens.json` — acompanha os fios dramáticos por personagem.
6. `06_sinopse_expandida.json` — aprofunda a sequência sem introduzir decisões sem origem.
7. `07_fichas_personagens.json` — desenvolve história, objetivo, motivação, conflito e mudança.
8. `08_cenas.json` — organiza a sinopse em cenas.
9. `09_cenas_detalhadas.json` — registra objetivo, conflito e virada/decisão em cada cena.
10. `10_conto.json` — novela literária em vinte capítulos para leitura integral.

`jornada_heroi.json` é uma sobreposição da Jornada do Herói; estágios opcionais ou sem função narrativa ficam identificados, sem serem forçados.

## Regra de brainstorm e rastreabilidade

As duas primeiras ideias de cada decisão recebem `descartada_primeiras_duas` e não alimentam etapas posteriores. Somente a ideia marcada como `selecionada` pode ser expandida, sempre como `proposta` até avaliação. Cada etapa usa `derivado_de` para apontar às unidades de origem, `expansao` para dizer o que acrescenta e `estado_revisao` (`atual` ou `revisar`) para sinalizar dependências a reexaminar. Se uma decisão anterior mudar, marque as etapas dependentes como `revisar` até atualizar suas expansões.

Separe `canone`, `crenca`, `depoimento`, `hipotese`, `proposta` e `pendencia`. A crença dos moradores de que a bruxa era má não muda o fato canônico de que ela era boa. As decisões narrativas novas, o nome Maura, o protagonista e a novela são propostas; os perfis dos 30 moradores e as regras da possessão vêm de `GDD.md`.

## Personagens e retratos

`03_personagens.json` inclui os 30 moradores canônicos, os três visitantes e Maura e Celina, figuras do passado da ilha. Celina aparece com a inicial enquanto não houver retrato aprovado. As 16 pessoas das famílias revistas usam as poses aprovadas em `assets/referencias-familias/`; as demais usam retratos conceituais em atlas, e Maura tem um retrato conceitual individual. Os retratos aprovados preservam a revisão de diversidade em `specs/arquivo/010-diversidade-visual-moradores/`; a página enquadra o rosto e identifica a origem visual de cada imagem. As seis famílias revistas seguem a especificação aprovada em `specs/arquivo/010-diversidade-visual-moradores/`: Batista, Neves e Costa são negras; Pires, Seixas e Gomes têm ascendência leste-asiática. Maura, que não possui modelo de jogo, usa retrato conceitual próprio.

## Ler a novela

A página `index.html` carrega os personagens e o texto diretamente de `snowflake/03_personagens.json` e `snowflake/10_conto.json`. Para abrir em navegador, sirva a raiz do repositório por HTTP (o `fetch` não funciona ao abrir diretamente como `file://`):

```sh
python3 -m http.server 8000
```

Depois acesse `http://localhost:8000/Lore/`. Clique num cartão para realçar as cenas relacionadas; use “Mostrar o conto inteiro” para voltar à leitura completa.

## Estado do cânone (GDD v0.7, 2026-12-05)

Decisões aprovadas na spec 159 (`docs/canon/decisoes-v0.7.md`) que deixam de ser proposta: protagonista **Nilo**, **Lara** e **Breno**; bruxa **Maura**; vilarejo **Ilha dos Trinta**; idoso **Joaquim**, que vive sozinho na L4; campanha híbrida com os três casos escritos (Artur → Luana → Ivo) e abertura M01. Cecília Moura mora na B3.

Continuam como proposta, e devem ser tratadas como `revisar` ao reescrever as etapas dependentes:

- **Morte persistente** substitui o reinício do dia como regra principal. A oferta de reinício em `plano_missoes.md` ("Falha de cura") passa a ser um recurso de conveniência opcional e não pode apagar a morte do cânone.
- **Vítimas dos três possuídos** aprovadas (ver GDD). A pessoa que tira a própria vida foi removida da história; nenhuma etapa da novela deve incluí-la.
- **Joaquim fora da A1:** cenas que o colocam em casa com Elisa, Mauro e Duda, e a ficha de Elisa ("separa os objetos de Joaquim"), precisam de ajuste. O estado civil de Joaquim e Elisa está em aberto no GDD.
- **Cecília na B3:** cenas de reunião e conflito que supõem a L4 ou a casa sozinha.
