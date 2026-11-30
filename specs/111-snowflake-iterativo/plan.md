# Implementation Plan: Snowflake Iterativo para a Lore de Freyja

**Branch**: `111-snowflake-iterativo` | **Date**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/111-snowflake-iterativo/spec.md`

## Summary

Refazer a estrutura de autoria em `Lore/` para que o brainstorm, as etapas formais do Snowflake, a Jornada do Herói e a novela formem uma cadeia rastreável. Para cada decisão narrativa inventada, guardar as duas primeiras ideias como descartadas e escolher apenas uma alternativa posterior que passe pela checagem de cânone e repetição. Os fatos já aprovados no GDD seguem como fonte, não como brainstorm.

## Technical Context

**Language/Version**: JSON padrão, HTML, CSS, JavaScript nativo e Markdown
**Primary Dependencies**: Nenhuma biblioteca externa ou build step
**Storage**: Arquivos versionados em `Lore/`
**Testing**: Validação manual de JSON, IDs de origem, ordem de brainstorm, rastreabilidade e abertura visual da página local; sem suíte automatizada
**Target Platform**: Navegador desktop e mobile servido localmente a partir do repositório
**Project Type**: Documentação narrativa estruturada com leitor local
**Performance Goals**: Abrir a página e percorrer personagens e novela sem chamadas externas
**Constraints**: Não alterar GDD sem aprovação; manter ideias descartadas fora do enredo; todas as etapas precisam declarar dependências; retratos são concept art
**Scale/Scope**: Etapas Snowflake 1–10, Jornada do Herói, novela curta integral em 15 capítulos (~7 mil palavras) e página local de personagens/leitura

## Constitution Check

- **Decisões do jogo permanecem no GDD**: PASS. Conteúdo inventado será proposta de Lore até aprovação; sem edição do GDD nesta entrega.
- **Separar cânone, crença, depoimento e hipótese**: PASS. O esquema preserva categorias, fontes e estados de decisão.
- **Entrega rastreável e retomável**: PASS. IDs de decisão, IDs de ideia, dependências e estados de revisão ligam brainstorm, expansões e cenas.
- **Unity/Blender**: N/A. A entrega é textual e não altera runtime, cenas ou assets.

## Pesquisa aplicada

O Snowflake formal será seguido na sequência de resumo em uma frase, parágrafo expandido, resumos de personagens, sinopse de uma página, sinopses por personagem/ponto de vista, sinopse expandida, fichas de personagem, lista de cenas, detalhamento opcional das cenas e rascunho. O brainstorm inicial e a estrutura de cenário/arranque/picos/final incorporam a organização do documento Arreal. Ver [research.md](research.md) para fontes e mapeamento.

## Modelo de autoria

### Regra de brainstorm

Cada decisão criativa recebe ID `D-###`. Ideias recebem ID estável e ordem de criação. Ideias 1 e 2 são sempre marcadas `descartada_primeiras_duas` e exigem uma razão específica. A ideia 3 ou a primeira ideia posterior que passe pelas verificações de consistência e repetição pode ser marcada `selecionada`; não é cânone até aprovação. Se uma candidata falhar, ela também é registrada como rejeitada e novas opções são criadas. Nenhuma ideia descartada alimenta expansões posteriores.

### Cadeia Snowflake

| Etapa | Artefato | Expansão e dependências |
|---|---|---|
| Brainstorm | `00_brainstorms.json` | Registra cada decisão, ideias ordenadas, descartes, seleção e razão. |
| 1 — frase | `01_resumo.json` | Expande as decisões selecionadas do brainstorm em uma frase central. |
| 2 — parágrafo | `02_estrutura.json` | Abre a frase em cenário, arranque, picos dramáticos e final. |
| 3 — personagens | `03_personagens.json` | Define protagonista e personagens com função, objetivo, conflito, motivação e mudança. |
| 4 — uma página | `04_sinopse_uma_pagina.json` | Expande as frases da estrutura em parágrafos ligados a IDs de origem. |
| 5 — ponto de vista | `05_sinopses_personagens.json` | Desdobra a história pela perspectiva de todos os personagens que aparecem no conto, incluindo o elenco completo da ilha e os três visitantes. |
| 6 — sinopse expandida | `06_sinopse_expandida.json` | Expande a sinopse e os fios de personagem sem contradizer etapas aprovadas. |
| 7 — fichas | `07_fichas_personagens.json` | Aprofunda história, objetivo, motivação, conflito, mudança e arco. |
| 8 — cenas | `08_cenas.json` | Converte sinopse e arcos em uma linha por cena, com personagem de ponto de vista. |
| 9 — detalhes de cena | `09_cenas_detalhadas.json` | Desenvolve objetivo/conflito/reviravolta ou reação/dilema/decisão. |
| 10 — conto | `10_conto.json` | Redige a novela curta em 15 capítulos, como prosa ficcional de leitura, a partir das cenas detalhadas. |
| Jornada do Herói | `jornada_heroi.json` | Camada transversal ligada às decisões, personagens, sinopses e cenas existentes. |

Esta numeração preserva a sequência formal de Ingermanson; o `Passo 0` e os campos de cenário/arranque/três picos/final de Arreal são integrados sem renumerar as etapas formais.

## Project Structure

### Documentação desta entrega

```text
specs/111-snowflake-iterativo/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── tasks.md
```

### Artefatos narrativos previstos

```text
Referencias/
├── Poses-Moradores/
└── Poses-Cais/
Lore/
├── README.md
├── jornada_heroi.json
├── index.html
├── reader.css
├── reader.js
├── assets/
│   ├── maura.png
│   ├── retratos-personagens.png
│   ├── retratos-casas-baixas-a.png
│   ├── retratos-casas-altas.png
│   ├── retratos-casas-leste.png
│   └── referencias-familias/ (16 poses aprovadas)
└── snowflake/
    ├── 00_brainstorms.json
    ├── 01_resumo.json
    ├── 02_estrutura.json
    ├── 03_personagens.json
    ├── 04_sinopse_uma_pagina.json
    ├── 05_sinopses_personagens.json
    ├── 06_sinopse_expandida.json
    ├── 07_fichas_personagens.json
    ├── 08_cenas.json
    ├── 09_cenas_detalhadas.json
    └── 10_conto.json
```

**Structure Decision**: Os arquivos existentes de Lore serão reorganizados para a ordem formal das etapas, preservando o histórico Git. JSON será a fonte única do conteúdo; a página carrega personagens e novela via `fetch` quando servida por HTTP local. Os rostos das famílias revistas usam cópias das 16 poses aprovadas, guardadas em `Lore/assets/referencias-familias/`; os demais vêm de quatro atlas conceituais e Maura terá um retrato conceitual próprio.

## Revisão após mudanças

Cada conteúdo derivado declara `derivado_de` e `expansao` (o que foi acrescentado ou alterado). Cada expansão guarda `estado_revisao`: `atual` ou `revisar`. Mudança numa ideia selecionada marca dependências diretas e transitivas como `revisar`; a revisão será concluída atualizando os documentos downstream antes de voltar a `atual`.

## Complexity Tracking

Sem violações da constituição.
