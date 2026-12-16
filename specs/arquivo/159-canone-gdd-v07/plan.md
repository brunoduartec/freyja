# Plano · 159 Decisões de cânone e GDD v0.7

**Spec** [spec.md](spec.md) · **Natureza** só documentação. Nenhum arquivo em `Freyja/` muda (SC-005).

## Abordagem

Entrega em quatro blocos curtos. O usuário decide; nenhuma decisão é tomada sem resposta explícita.

1. **Levantamento** — ler `GDD.md` (abertura, ciclo diário, composição residencial, "Decisões em aberto"), `Lore/` (README, `plano_missoes.md`, `continuidade_edicao_editorial.md`, brainstorms) e `docs/ROADMAP.md` §1. Listar, por tema, o que cada fonte diz e quais arquivos mencionam o termo (base do campo "impacto").
2. **Documento de decisões** — criar `docs/canon/decisoes-v0.7.md` com 8 seções (FR-001). Cada seção: contexto, 2–3 opções com impacto em conteúdo, recomendação do `game-designer`, e campos `Escolha`, `Data`, `Motivo`, `Invalida` em branco.
3. **Rodada de decisão** — apresentar ao usuário na ordem de dependência: (1) campanha → (2) morte → (4) idoso → (8) casa afastada → (3, 5, 6, 7). Cada resposta é gravada no documento antes da pergunta seguinte. Um item pode ser delegado ao playtest, com motivo registrado.
4. **Aplicação** — GDD v0.7 (com changelog curto no topo), ajustes mínimos na Lore (estado `proposta` → decidido, `revisar` nas etapas invalidadas), `specs/README.md`, congelamento da ferramentaria e correção do `docs/ROADMAP.md`.

## Decisões de método

- **Fatos, depoimentos, hipóteses, propostas:** manter a separação já usada no GDD e na Lore (`canone`, `crenca`, `depoimento`, `hipotese`, `proposta`, `pendencia`).
- **Lore não é reescrita.** Só se troca o estado onde a decisão foi tomada; a novela e suas fichas dependentes recebem `revisar` quando a decisão divergir da proposta.
- **Congelamento da ferramentaria:** registrado em `docs/canon/congelamento-ferramentaria.md` (escopo congelado, critério para descongelar: uma entrega de jogo travada por causa da ferramenta). Pendências vão para `specs/backlog/`.
- **`specs/README.md`:** gerar a tabela a partir de `ls specs/` e do estado em cada `tasks.md`/`spec.md`; marcar como "sem estado registrado" o que não tiver evidência, em vez de inferir.

## Verificação

- Busca por termos substituídos (por exemplo "a identificar", "pendente" para o idoso e a casa afastada) em `GDD.md` e `Lore/`, sem ocorrência desatualizada (SC-003).
- Conferir que a seção "Decisões em aberto" tem no máximo 5 itens (SC-002).
- `git diff --stat main` sem caminhos em `Freyja/` (SC-005).
- Conferir que todas as pastas de `specs/` aparecem em `specs/README.md` (SC-004).

## Delegação

Sessão principal prepara o levantamento e conduz a rodada de decisão. `game-designer` redige opções e recomendações (T2). `validator` faz a conferência independente das buscas e do diff (T9). Nada de `implementer`: não há código.

## Riscos

- A decisão 1 muda o escopo das Fases 2–5; registrar claramente o que cada opção implica em número de cenas, diálogos e variantes.
- A decisão 4 mexe na composição das 12 casas e pode invalidar agendas e fichas já produzidas; listar os NPCs afetados, sem alterá-los aqui.
