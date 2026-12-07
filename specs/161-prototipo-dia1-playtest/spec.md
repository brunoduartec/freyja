# Especificação · 161 Protótipo web e playtest do Dia 1

**Branch** `161-prototipo-dia1-playtest`  
**Data** 2026-12-05  
**Estado** Rascunho para aprovação  
**Origem** Gate da Fase 1 de [`docs/ROADMAP.md`](../../docs/ROADMAP.md), com o design da spec 160 ([`docs/design/`](../../docs/design/)) e o backlog [`prototipo-playtest-dia1.md`](../backlog/prototipo-playtest-dia1.md).  
**Natureza** Protótipo web local (HTML e JavaScript, sem Unity, Blender ou backend) e documentação de playtest. Nenhuma mudança em `Freyja/`.

## Contexto

O design do Dia 1 existe só no papel: bíblia, grafo de 24 pistas e 7 conclusões, matriz de sinais, fluxos de UX. O gate da Fase 1 pergunta se o Dia 1 é **solucionável e interessante** para quem não escreveu o caso: 3 de 5 testadores devem resolvê-lo por pelo menos duas rotas e descrever o raciocínio. Isso só se mede com pessoas jogando.

A spec 009 já entregou o **motor web** em `Tools/MysteryWeb` (personagens clicáveis, falas, apresentação de pistas, hipóteses sustentadas, cenários de perda de fonte, caminhos e exportações), com o caso "A partida de Ivo" (3 personagens, 8 evidências). Esta entrega **reaproveita o motor** e acrescenta um segundo caso, o Dia 1 de Artur, sem reescrevê-lo.

## Cenários e testes

### US1 — Jogar o Dia 1 no navegador (P1)

Como testador, quero chegar ao largo, conversar, examinar lugares, registrar pistas, levantar hipóteses e entregar a lagarta a alguém, para tentar curar quem eu acho que está possuído.

1. Abrir o protótipo em `http://localhost` e escolher o caso "Dia 1 · Artur". O texto de abertura apresenta a chegada, a contagem de Artur e a pergunta humana de Ivo (M01), sem revelar a possessão.
2. Examinar locais (galpão, cais, sala comunitária, horta, enseada, casa de Rosa) e conversar com Artur, Rosa, Caio, Nuno, Rita, Joaquim e Luana. As pistas do grafo (E01 a E25) aparecem conforme os pré-requisitos.
3. O caderno separa **fato observado**, **depoimento** e **hipótese**, mostra fonte e local e nunca confirma uma hipótese.
4. Um relógio simples, medido em ações (por exemplo 24), leva ao pôr do sol. Perguntar (primeira vez) e examinar consomem 1 ação; mostrar pista, avançar fala, ler o caderno, confrontar e propor não consomem. *(Errata 2026-12-06: a versão aprovada dizia que diálogo não consome; a mecânica de `docs/design/mecanica-conclusao.md` §5 definiu Perguntar = 1 ação.)*
5. O jogador pode **entregar a lagarta** a qualquer personagem presente. Certo: Artur curado. Errado: a lagarta escapa e reaparece na horta, e a entrega errada custa 3 ações (`wrongDeliveryCost`). *(Errata 2026-12-06: antes dizia «sem ações extras»; o custo vem de `mecanica-conclusao.md` §4, a calibrar no playtest.)* Sem entrega até o fim: Artur mata uma vítima sorteada entre Raul, Lídia e Marina, com a mensagem de morte.

### US2 — Rodar o playtest com protocolo fixo (P1)

Como autor, quero um roteiro de sessão e um questionário curtos para comparar resultados entre testadores.

1. Cada sessão tem consentimento, instrução inicial sem spoiler, uso do protocolo "pensar em voz alta" e questionário final.
2. O protótipo registra, em arquivo local exportável, o log de cada sessão: ações, pistas obtidas, hipóteses, entrega e resultado, sem dados pessoais.
3. A sessão de teste de 3 a 5 pessoas mede os critérios do gate (US3).

### US3 — Medir o gate e decidir (P1)

1. O relatório informa, por testador: resolveu? por qual rota? em quantas ações? entregou errado quantas vezes? o que disse sobre fato, depoimento e hipótese? quais pistas nunca encontrou?
2. O relatório compara com o gate: **pelo menos 3 de 5 resolvem o Dia 1 por duas rotas distintas e descrevem o raciocínio**.
3. Cada problema encontrado vira ajuste de grafo, bíblia ou conteúdo, com decisão do usuário quando mudar cânone.

## Requisitos

- **FR-001** — Criar `Tools/MysteryWeb/data/case-dia1.json` no contrato do `case.json` existente, gerado ou conferido a partir de `docs/design/grafo-pistas-dia1.json`. Estender o contrato só no que o Dia 1 exigir (relógio por ações, entrega da lagarta, pôr do sol), documentando a extensão e sem quebrar o caso atual.
- **FR-002** — Texto autoral do Dia 1 para os sete personagens e os locais, em português, mantendo o que o GDD v0.7 e a Lore já dizem. Falas novas ficam marcadas como propostas de autoria no dossiê.
- **FR-003** — Seleção de caso no protótipo, com o Dia 1 e o caso da 009 coexistindo. Reiniciar restaura o caso escolhido.
- **FR-004** — Relógio por ações, pôr do sol com cura ou morte (vítima sorteada com semente gravada no log), lagarta que escapa e game over do Dia 1 (Artur não curado encerra o Dia 1 com a morte; o jogador pode recomeçar).
- **FR-005** — Caderno com abas de fato, depoimento e hipótese, fonte e local por item, e confronto de duas peças, conforme `docs/design/fluxos-ux.md`.
- **FR-006** — Log de sessão exportável em JSON local, sem identificar a pessoa.
- **FR-007** — Testes automatizados no estilo de `Tools/MysteryWeb/tests` (Node, sem pacotes): validação do caso, solucionabilidade pelas duas rotas, entrega errada e certa, relógio e pôr do sol, log.
- **FR-008** — Criar `docs/playtest/protocolo-dia1.md` (roteiro, instrução, consentimento, questionário de 6 a 8 perguntas, planilha de resultados) e `docs/playtest/relatorio-dia1.md` (modelo preenchido ao fim).
- **FR-009** — Promover o backlog: remover de `specs/backlog/prototipo-playtest-dia1.md` o que esta spec cobre e manter só pesquisa de referências restante e grafos dos dias 2 e 3, atualizando links.

### Entidades

- **Caso** — personagens, locais, evidências, interações, hipóteses, cenários (contrato da 009 mais extensões do Dia 1).
- **Sessão** — semente, ações, pistas, hipóteses, entrega e resultado.
- **Relatório de playtest** — resultados por testador e decisão do gate.

## Critérios de sucesso

- **SC-001** — Um jogador chega do início à cura de Artur pelo navegador sem instalar pacotes, usando só `python3 -m http.server`.
- **SC-002** — Os testes automatizados passam e provam que cada conclusão do grafo é alcançável por pelo menos duas rotas no jogo, e que a entrega errada não encerra o jogo.
- **SC-003** — O caso da 009 continua funcionando (testes existentes passam).
- **SC-004** — Pelo menos 3 testadores jogam o Dia 1 e o relatório registra o resultado do gate ("3 de 5 por duas rotas" ou o que faltou).
- **SC-005** — Cada ajuste decorrente do playtest está registrado com a decisão correspondente; nenhuma mudança de cânone entra sem resposta do usuário.
- **SC-006** — Nenhum arquivo em `Freyja/` foi alterado.

## Premissas e recorte

- **Testadores.** O usuário recruta as pessoas e conduz ou acompanha as sessões; eu preparo protocolo, protótipo e relatório. Se houver menos de 5 pessoas, o relatório registra o tamanho da amostra e não declara o gate "aprovado".
- **Interface.** Interface simples e acessível por mouse e teclado, como a 009; não é a UI final.
- **Conteúdo novo.** As pistas E15, E24 e E25 e os sinais propostos da matriz entram no protótipo como hipóteses de autoria a validar.
- **Fora de escopo.** Unity, arte, áudio, os dias 2 e 3, os 30 moradores, a festa, a pesquisa de referências restante e qualquer integração com cenas.
- **Risco.** O protótipo mede o desenho do Dia 1, não o jogo final; a escrita fraca pode mascarar um bom desenho. O relatório separa problemas de texto de problemas de regra.
