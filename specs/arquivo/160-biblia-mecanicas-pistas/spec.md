# Especificação · 160 Bíblia de mecânicas e grafo de pistas do Dia 1

**Branch** `160-biblia-mecanicas-pistas`  
**Data** 2026-12-05  
**Estado** Rascunho para aprovação  
**Origem** Fase 1 (design) de [`docs/ROADMAP.md`](../../../docs/ROADMAP.md), com o cânone da spec 159 ([`docs/canon/decisoes-v0.7.md`](../../../docs/canon/decisoes-v0.7.md), [`GDD.md`](../../../GDD.md) v0.7).  
**Natureza** Somente documentação e dados de design. Nenhuma mudança em Unity, Blender, cenas ou código.

## Contexto

O cânone está fechado: campanha escrita (Artur → Luana → Ivo), morte persistente, vítimas aprovadas e exceção removida. Falta transformar isso em **regras exatas** e em um **grafo de pistas verificável** antes de qualquer sistema no Unity. A decisão 1 do roadmap ("provar o loop antes de produzir em escala") depende de saber, no papel, se o Dia 1 é solucionável por mais de uma rota.

A spec 009 (MVP web de pistas) já define contratos de dados (`specs/009-sistema-misterio/data-model.md`) para evidência, hipótese, rotas E/OU e cenários. Esta entrega **reaproveita esses contratos** e não cria formato novo, salvo onde o cânone v0.7 exigir.

## Cenários e testes

### US1 — Regras sem ambiguidade (P1)

Como desenvolvedor, quero uma bíblia que diga exatamente o que o relógio, a possessão, a lagarta, o caderno e a festa fazem, inclusive nos casos de borda.

1. Para cada sistema, a bíblia traz estados, transições, entradas, saídas e o que pausa ou avança o relógio.
2. Cada caso de borda tem regra escrita e um exemplo com números (contagem em terra, mortes, visitantes a bordo).
3. Dois leitores independentes, ao aplicar a bíblia ao mesmo cenário, chegam ao mesmo resultado.

### US2 — Resolver as duas pendências do cânone (P1)

1. **Contagem do amanhecer com morte persistente:** a bíblia decide se a possessão escrita segue o gatilho de mais de 30 em terra ou o ignora, e mostra a tabela de contagens por dia em cada cenário de mortes e de visitantes a bordo.
2. **Ivo sem cura no dia 3:** a bíblia decide entre game over e festa ainda possível, com consequência para a missão M08 e para o epílogo.
3. Cada decisão aparece como proposta do `game-designer` com opções e impacto, e só entra no cânone após resposta explícita do usuário.

### US3 — Grafo de pistas do Dia 1 (P1)

Como autor, quero saber quais pistas existem, de onde vêm e se o Dia 1 (M01–M04, Artur) é solucionável.

1. Cada pista tem `id`, fonte, natureza (fato observado, depoimento ou hipótese), pré-requisitos e o que ela concede.
2. Cada conclusão necessária do Dia 1 tem **pelo menos duas rotas independentes**, uma delas por exploração e outra por conversa quando possível.
3. A verificação do grafo aponta pistas inacessíveis, conclusões com rota única e dependências circulares.
4. O Dia 1 continua solucionável depois de qualquer uma das mortes persistentes anteriores ao dia (nenhuma, no Dia 1) e mostra o risco de pistas que dependem das vítimas de Artur (Raul, Lídia, Marina) para os dias seguintes.

### US4 — Matriz de sinais de Artur e fluxos de UX (P2)

1. Matriz **sinal normal × sinal possuído** para Artur e para os moradores que o cercam no Dia 1 (Rosa, Caio, Raul, Nuno e Luana), usando as fichas do GDD.
2. Wireframes em texto ou imagem simples: caderno, diálogo com assunto condicional, entrega da lagarta (certa e errada), pôr do sol com morte, game over e reinício.
3. A mensagem de morte e a de cura usam texto que o jogador reconhece como fato, e o caderno separa fato observado, depoimento e hipótese.

## Requisitos

- **FR-001** — Criar `docs/design/biblia-mecanicas.md` com seções: relógio de partida, estado da partida, possessão, lagarta rosa, caderno, diálogo condicional, festa, morte persistente, game over e reinício. Cada seção segue o formato estados → transições → casos de borda → exemplo numérico.
- **FR-002** — Resolver as duas pendências do cânone (US2). As decisões do usuário são registradas em `docs/canon/decisoes-v0.7.md` (seção "Decisões pós-v0.7") e refletidas no GDD como v0.7.1.
- **FR-003** — Criar `docs/design/grafo-pistas-dia1.json` (ou `.md` com tabela equivalente) no contrato da spec 009, cobrindo M01–M04 e as conclusões do Dia 1, e `docs/design/grafo-pistas-dia1.md` com a leitura humana e as rotas.
- **FR-004** — Criar um verificador simples e reproduzível (script Python ou Node em `Tools/`) que lê o grafo e informa: conclusões com menos de 2 rotas, pistas inacessíveis, ciclos e pistas cuja única fonte é uma possível vítima. O script não altera o jogo nem importa Unity.
- **FR-005** — Criar `docs/design/matriz-sinais-dia1.md` e `docs/design/fluxos-ux.md` (US4).
- **FR-006** — Registrar o que ficou para a spec seguinte (protótipo web ou de papel, playtest com 3 a 5 pessoas e pesquisa de referências) em `specs/backlog/` ou na spec 161, sem executá-lo aqui.

### Entidades

- **Regra de sistema** — estados, transições, casos de borda, exemplo.
- **Pista** — fonte, natureza, pré-requisitos, concede, rotas.
- **Conclusão necessária** — o que o jogador precisa entender no Dia 1 (por que Ivo precisa partir, por que Artur quer que saiam, quem está possuído, onde está a lagarta, a quem entregar).
- **Sinal** — comportamento normal e possuído, observável por fala, rotina ou local.

## Critérios de sucesso

- **SC-001** — Todas as seções da bíblia têm ao menos um caso de borda com exemplo numérico, e as duas pendências do cânone estão decididas pelo usuário.
- **SC-002** — O verificador roda sem erro sobre o grafo e informa zero conclusões com rota única, zero pistas inacessíveis e zero ciclos.
- **SC-003** — Cada conclusão necessária do Dia 1 tem pelo menos duas rotas independentes (fontes diferentes), e as pistas das três vítimas de Artur não são fonte única de nenhuma conclusão.
- **SC-004** — Um leitor que não participou da autoria consegue, com a bíblia e o grafo, descrever como chegar a Artur e curá-lo sem receber a resposta pronta.
- **SC-005** — Nenhum arquivo em `Freyja/` (Unity) foi alterado.

## Premissas e recorte

- **Fluxo.** O `game-designer` redige opções e recomendações; o usuário decide as duas pendências. Nenhuma regra nova de cânone entra sem resposta explícita.
- **Base.** Reaproveitar `Lore/plano_missoes.md` (M01–M04), `specs/009-sistema-misterio/data-model.md` e `GDD.md`. Não reescrever a Lore.
- **Dias 2 e 3.** Só são tocados nos casos de borda (contagem, Ivo sem cura). O grafo completo deles fica para uma spec própria depois do playtest do Dia 1.
- **Fora de escopo.** Protótipo jogável (web ou papel), playtest, pesquisa de referências (`docs/research/`), implementação em Unity, arte, áudio, novos diálogos finais, mudanças em cena e qualquer alteração de código de jogo.
- **Risco.** Se o Dia 1 só tiver rota única para uma conclusão, a spec registra a lacuna e propõe a pista que falta; ela não é aplicada aqui.
