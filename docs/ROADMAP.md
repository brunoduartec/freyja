# Freyja · Roadmap de desenvolvimento

*Proposta para avaliação · 2026-12-04 · Fontes: `GDD.md` v0.6, constituição 1.0.0, `Lore/` (Snowflake, `plano_missoes.md`, continuidade), `specs/001–143`, `docs/freyja-studio/`, relatórios de NPC na raiz.*

Este documento é uma proposta. O GDD continua guardando as decisões do jogo, e cada etapa abaixo vira uma ou mais specs curtas, cada uma com aprovação própria (fluxo Spec Kit do `AGENTS.md`).

---

## 1. Diagnóstico: onde o projeto está

### O que já existe (base técnica forte)

| Área | Estado | Specs/evidência |
| --- | --- | --- |
| Mundo | Ilha, relevo, cais, píer, escadas jogáveis, meio-fio, vegetação, grama com vento, água, gaivotas, barcos atracados, ciclo dia/noite, luzes noturnas | 003–060, 067–079, 088, 136–139 |
| Visual | Renderer pixelado/retro, comparação visual | 014, 136 |
| Jogador | Caminhada, corrida, salto, câmera de exploração, subida e descida de escadas com pés ajustados | 002, 041, 056, 063, 071–073 |
| Interação | Diálogo com assuntos condicionais e legenda, enquadramento de diálogo, inventário e coletáveis, mochila | 061, 062, 064–066 |
| NPCs | Smart Objects, agenda (core .NET), execução de atividades, navegação, animação, integração no mundo, debug monitor, Schedule Editor, coleta de água | 085–097 |
| Ferramentas | Freyja Studio (encaixe de props, catálogo, escala, MCP), Action Composer (sequências, eventos de prop, ciclo de vida, timeline, templates), Interaction Point Editor (perfis, slots, fluxo guiado, MCP) | 098–134, 140–141 |
| Narrativa | Novela de 20 capítulos (Snowflake), jornada do herói, proposta de campanha com 9 missões e ordem Artur → Luana → Ivo | 110, 111, `Lore/` |

### O que ainda falta (o jogo em si)

O jogo ainda **não tem nenhum dos seus sistemas centrais**. A spec 009 (mistério) tem 30 tarefas e só uma marcada como feita. Faltam:

- **Relógio de partida:** três dias, pausa em diálogo e leitura, amanhecer e pôr do sol como eventos de regra.
- **Possessão:** contagem de pessoas em terra, sorteio do possuído, sinais de comportamento, vítimas e morte fora de cena.
- **Lagarta rosa:** busca, entrega, erro recuperável e fuga.
- **Caderno:** separar fato observado, depoimento e hipótese, com a fonte de cada registro.
- **Festa de ações de graças:** condição de vitória, game over e reinício.
- **Elenco:** os 30 moradores (hoje só cerca de 3–5 têm rig e agenda), com retratos, rotinas e diálogos.
- **Interiores:** os 5 previstos (venda, sala comunitária, galpão, 2 residências).
- **Produção:** áudio, UI final, save e opções, build jogável.

**Leitura:** a infraestrutura cresceu muito antes do *core loop* ter sido testado. O maior risco do projeto hoje é de **design**: não sabemos se a investigação é divertida e solucionável. Não é um risco técnico. O roadmap reequilibra isso: primeiro provar o loop, depois produzir conteúdo em escala.

### Divergências que precisam de decisão (GDD × Lore)

| Tema | GDD | Lore (proposta) |
| --- | --- | --- |
| Nomes dos visitantes | Sem nome | Nilo (protagonista), Lara, Breno |
| Idoso que conheceu a bruxa | Identidade pendente; precisa morar sozinho | Joaquim, que no GDD mora em A1 com a família |
| Nome da bruxa | Não definido | Maura |
| Estrutura da campanha | Sorteio do possuído, vitória possível no dia 1 | Três atos escritos (Artur → Luana → Ivo), falha leva a reiniciar o dia |
| Persistência da morte | Mortes alteram a vila | Reinício no começo do dia (sem ramificar o luto) |
| Também em aberto | Nome do vilarejo, acontecimento inicial e motivo para ficar, exceção que se mata (removida na v0.7), 3 vítimas por possuído (decididas na v0.7), posição da casa afastada, duração do dia, plataformas e controles | |

---

## 2. Princípios do roadmap

1. **Provar o loop antes de produzir em escala.** Nenhum dos 30 moradores entra em produção de arte antes de o Dia 1 jogável passar no playtest.
2. **Papel e simulação antes do Unity.** O mistério é validado como grafo de pistas (protótipo web da 009 ou papel). O Unity entra quando a solucionabilidade estiver comprovada.
3. **Congelar a ferramentaria.** Studio, Composer e Interaction Editor só evoluem quando uma entrega de jogo travar por causa deles.
4. **Cada fase termina num gate jogável**, com playtest registrado.
5. **Conteúdo orientado por dados.** Diálogos, pistas, possessão e agendas ficam em JSON/ScriptableObject versionados, o que permite gerar dossiê, testes e balanceamento a partir da mesma fonte.

---

## 3. Fases

Os tamanhos são relativos (P ≈ 1–2 specs, M ≈ 3–5, G ≈ 6+). Para um desenvolvedor solo com agentes, uma fase M leva tipicamente de 2 a 4 semanas.

### Fase 0 · Consolidação e decisões (P) — *concluída em 2026-12-05 (spec 159)*

**Objetivo:** fechar o que está aberto e alinhar o cânone.

- Concluir ou encerrar 142 (auditoria runtime) e 143 (vertical slice de NPC). Integrar à `main`. Decidir o destino de `Horta/` e dos JSON modificados do Studio.
- Declarar o **congelamento da ferramentaria** e mover as melhorias pendentes para `specs/backlog/`.
- **Workshop de decisões** (game designer + usuário), resultando no **GDD v0.7**:
  - visitantes, idoso e moradia (se for Joaquim, redistribuir A1), nome da bruxa e do vilarejo;
  - **campanha escrita em 3 atos ou sorteio sistêmico** (a decisão mais importante: muda a escala de conteúdo em cerca de 3 a 10 vezes);
  - morte persistente ou reinício do dia;
  - acontecimento inicial e motivo para ficar.
- Atualizar `specs/README.md` (a tabela está desatualizada desde a 005).

**Gate:** GDD v0.7 aprovado e lista de decisões em aberto reduzida ao que só o playtest resolve (duração do dia, dificuldade).

### Fase 1 · Pesquisa e pré-produção de design (M)

**Pesquisa (documentar em `docs/research/`):**

| Tema | Referências a estudar | Pergunta |
| --- | --- | --- |
| Dedução com registro | *Return of the Obra Dinn*, *The Case of the Golden Idol*, *Shadows of Doubt* | Como o jogador confirma uma dedução sem receber a resposta pronta? |
| Loop temporal e rotinas | *Majora's Mask*, *Outer Wilds*, *The Sexy Brutale*, *Twelve Minutes* | Como a rotina observável vira pista, e como o reinício preserva o conhecimento do jogador? |
| Diálogo investigativo | *Disco Elysium*, *Pentiment*, *Her Story*, *Paradise Killer* | Como separar boato, depoimento e fato na interface? |
| Comunidade e escolhas | *Pentiment* (vila), *Kentucky Route Zero*, *Night in the Woods* | Como fazer 30 pessoas parecerem uma comunidade sem conteúdo infinito? |
| Low poly com pixel | Jogos de PS1 e o retro indie atual (*Signalis*, *Paratopic*, *Dread Delusion*) | Legibilidade de rostos e pistas a 480×270 |
| Folclore | Comunidades pesqueiras e insulares lusófonas, festas de ação de graças, bruxaria no imaginário açoriano e caiçara | Autenticidade cultural da vila e da festa |

**Design (entregáveis):**

- **Bíblia de mecânicas:** regras exatas do relógio, da possessão, da lagarta, do caderno e da festa, incluindo os casos de borda (festa durante uma possessão ativa, lagarta perdida perto do pôr do sol).
- **Grafo de pistas do Dia 1 (M01–M04):** cada pista com fonte, tipo (fato, depoimento ou hipótese), pré-requisito e, para cada conclusão necessária, pelo menos duas rotas.
- **Matriz de possessão:** sinal normal × sinal possuído por morador, e as 3 vítimas de cada possuído.
- **Protótipo de papel ou web (spec 009):** jogar o Dia 1 com cartas e fichas, ou na ferramenta web, com 3 a 5 testadores.
- **Fluxos de UX:** wireframes do caderno, do diálogo, da entrega da lagarta, do pôr do sol e do game over.

**Gate:** pelo menos 3 de 5 testadores resolvem o Dia 1 no protótipo, por pelo menos duas rotas distintas, e descrevem o raciocínio.

### Fase 2 · Core loop no Unity: "Dia de Artur" (M/G)

**Objetivo:** primeira versão jogável do GDD ("Primeira versão jogável", itens 2 e 3), já com o ciclo diário.

Sistemas (uma spec cada, nesta ordem):

1. **Relógio de partida:** dia, amanhecer e pôr do sol como eventos; pausa em diálogo e leitura; aceleração no debug. O `CoastalDayNight` existente é reaproveitado.
2. **Estado da partida:** população em terra, vivos, curados, mortos, partidos. Save do estado em memória e reinício.
3. **Caderno:** entradas com fonte, local e tipo; hipóteses do jogador; abre perguntas novas no diálogo (estende a 061).
4. **Diálogo condicional v2:** condições sobre caderno, estado e horário; variantes por possessão (estende 061 e 064).
5. **Possessão:** sorteio (ou roteiro, conforme a Fase 0), troca de linhas e de comportamento, sinal visual sutil.
6. **Lagarta rosa:** spawn, busca, entrega, erro e fuga (estende o inventário da 065).
7. **Resolução do pôr do sol:** mensagem de morte, consequência, game over e reinício.
8. **Encontro com Artur** (retomar `backlog/encontro-com-artur`) e o pacote de conteúdo do Dia 1 com Artur, Rosa, Caio, Nuno e Luana.

**Testes:** EditMode para as regras (contagem 33/32/31, exclusões do idoso e dos visitantes, entrega errada) e PlayMode para o percurso completo, do desembarque à cura.

**Gate (playtest 1, 5 pessoas):** o jogador entende por que ficar, identifica Artur sem indicação direta, recupera a lagarta após um erro e reinicia após uma falha. Medir o tempo até o largo (meta: cerca de 1 min) e a duração ideal do dia.

### Fase 3 · Dia 1 completo e fatia vertical de qualidade (G)

- Conteúdo de M01–M04: Rita, Nuno, Joaquim, Rosa, sala comunitária, fragmento da cisterna.
- **Interiores:** galpão do cais e sala comunitária (os 2 primeiros dos 5).
- **Rotinas dos moradores do Dia 1** usando o pipeline de agenda, Studio e Interaction Points (aqui a ferramentaria finalmente paga o investimento).
- **Arte de produção para cerca de 8 personagens:** pipeline Tripo → Blender → Unity congelado em checklist (escala, pivô, atlas, rig).
- **Áudio base:** ambiência (ondas, madeira, vento, trabalho), passos, UI e uma camada de tensão para a possessão.
- **UI final do caderno e do diálogo**, testada a 480×270 com a UI em resolução nativa.
- **Fatia vertical em build** (não só no Editor).

**Gate (playtest 2, 8–10 pessoas, build):** taxa de conclusão do Dia 1, tempo médio, pontos de travamento (heatmap ou log de interações), legibilidade de rostos e pistas, e nota de "vontade de continuar".

### Fase 4 · Campanha: dias 2 e 3, festa e finais (G)

- M05–M09: a voz de Luana, o caso dos Seixas, a água por baixo, o resgate de Ivo, a festa.
- **Sistema de união e contribuição de bom grado:** como o jogador favorece a reconciliação sem revelar a finalidade (bíblia de design da Fase 1).
- **Finais:** vitória, game over no dia 3, epílogo do 4º amanhecer e a variante de vitória precoce, se mantida.
- Consequências das mortes na vila (escopo conforme a decisão da Fase 0).
- Os 3 interiores restantes.

**Gate (playtest 3, campanha completa):** a contagem em cada amanhecer está correta, as revelações chegam em sequências alternativas, nenhuma contribuição para a festa é forçada e a conclusão sai em 3 a 5 horas (meta a calibrar).

### Fase 5 · Elenco completo e vila viva (G, em paralelo com a 4)

- **30 moradores:** modelo, retrato, rig, agenda de 24 h, linhas normais e possuídas.
- Produção em lotes por casa (B, A, L), com um checklist de aceite por personagem: legível na câmera do jogo, rotina coerente com o GDD, sinais de possessão distinguíveis.
- Redistribuição das 12 casas após a decisão sobre o idoso.
- **Orçamento de performance:** 30 NPCs ativos com LOD de agenda (simulação lógica fora do raio de visão).

### Fase 6 · Polimento e produção (M/G)

- Save e load entre sessões, opções (áudio, vídeo, controles, acessibilidade: tamanho de texto, legendas, daltonismo para a lagarta e as marcas azuis).
- Suporte a gamepad e definição das plataformas (decisão em aberto do GDD).
- Onboarding: os primeiros 10 minutos ensinam o caderno e o relógio sem tutorial textual excessivo.
- Mixagem de áudio, trilha e efeitos da possessão.
- Localização (pt-BR como base, en como segunda língua), com textos externos em tabela.
- Performance e build: perfil em hardware-alvo, tempo de carregamento, memória.

### Fase 7 · Alpha, beta e lançamento (M)

- **Alpha fechado** (conteúdo completo, bugs conhecidos), **beta** (polido) e build de demonstração do Dia 1.
- Telemetria opt-in mínima: onde jogadores travam, taxa de vitória por dia.
- Página da loja, trailer com o visual PS1, imprensa e festivais (por exemplo, Steam Next Fest com a demo do Dia 1).
- Plano pós-lançamento: correções e eventual modo "sorteio sistêmico", caso a campanha escrita seja a base.

---

## 4. Estratégia de testes (transversal)

| Camada | O que cobre | Quando |
| --- | --- | --- |
| **Unitário (.NET/EditMode)** | Regras de população, sorteio, vítimas, exclusões, relógio, condições de diálogo | Toda spec de sistema |
| **Simulador de solucionabilidade** | A partir dos dados de pistas: toda conclusão necessária tem pelo menos 2 rotas e nenhuma pista se torna inacessível após uma morte | CI, sempre que o conteúdo mudar |
| **PlayMode automatizado** | Percursos críticos: desembarque → largo, conversa → caderno, cura, game over → reinício | Fim de cada fase |
| **Soak de NPC** | Vários dias simulados sem recursos órfãos (base 093/094) | Ao mudar agendas e elenco |
| **Validação visual** | Câmera real a 480×270: rostos, pistas, marca azul, lagarta | Toda mudança de arte |
| **Playtest guiado** | Protocolo fixo: pensar em voz alta, questionário curto, log de interações | Gates das Fases 1–4 e 7 |
| **Manual** | `specs/backlog/plano-de-testes-manuais.md`, atualizado por spec | Contínuo |
| **Performance** | Frame time, NPCs ativos, memória no hardware-alvo | Fases 3, 5 e 6 |

**Métricas de playtest:** conclusão por dia, tempo até a primeira pista, número de entregas erradas, pistas nunca encontradas, confusão entre fato e boato (questionário) e reconhecimento de personagens pelo visual (pedir para nomear 5 rostos).

---

## 5. Riscos principais

| Risco | Impacto | Mitigação |
| --- | --- | --- |
| Loop de dedução pouco divertido ou óbvio demais | Crítico | Fase 1 em papel ou web antes do Unity; playtests nos gates |
| Explosão de conteúdo (30 personagens × estados × dias) | Alto | Decidir campanha escrita × sistêmica na Fase 0; produção por lotes; dados com simulador |
| Ferramentaria continua consumindo o tempo | Alto | Congelamento formal; evoluir só quando uma entrega de jogo travar |
| Legibilidade a 480×270 (rostos, pistas) | Médio | Testes visuais com câmera real em cada lote de arte |
| Performance com 30 NPCs | Médio | LOD de simulação; soak tests |
| Ambiguidade do cânone (GDD × Lore) | Médio | GDD v0.7 na Fase 0; Lore marcada como proposta até aprovação |
| A festa de "bom grado" é difícil de traduzir em mecânica | Alto | Prototipar cedo (Fase 1) com 2 a 3 alternativas de design |

---

## 6. Próximos passos imediatos (atualizado em 2026-12-05)

1. ~~Fechar 142 e 143 e integrar à `main`.~~ Feito.
2. ~~Decisões de cânone (GDD v0.7).~~ Spec **159**, decisões em `docs/canon/decisoes-v0.7.md`. Vítimas aprovadas; a exceção que se mata foi removida da história.
3. ~~Bíblia de mecânicas e grafo de pistas do Dia 1.~~ Spec **160** (`docs/design/`), com verificador em `Tools/Design/`.
4. Em andamento: spec **161** (protótipo web do Dia 1 em `Tools/MysteryWeb` e playtest, protocolo em `docs/playtest/`). Protótipo pronto; falta o playtest com 3 a 5 pessoas. Depois: pesquisa de referências e grafos dos dias 2 e 3 (`specs/backlog/prototipo-playtest-dia1.md`).
