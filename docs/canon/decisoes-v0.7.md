# Freyja · Decisões de cânone para o GDD v0.7

*Spec 159 · Rascunho para decisão · 2026-12-05 · Fontes: `GDD.md` v0.6, `Lore/` (proposta editorial), `docs/ROADMAP.md` §1, `specs/009-sistema-misterio`.*

Cada seção traz opções, impacto e recomendação. Os campos **Escolha**, **Data**, **Motivo** e **Invalida** são preenchidos na rodada de decisão. Nada aqui altera o cânone antes da escolha. A ordem de resposta segue as dependências: **1 → 2 → 4 → 8 → 3, 5, 6, 7**.

Legenda de impacto: **C** = conteúdo a produzir, **S** = sistemas, **L** = Lore, **A** = agendas e fichas existentes.

---

## 1. Estrutura da campanha

**Divergência.** O GDD define um sorteio do possuído a cada amanhecer, com vitória possível no dia 1. A Lore escreve três atos (Artur → Luana → Ivo) e um epílogo.

| Opção | Descrição | Impacto |
| --- | --- | --- |
| **A. Roteirizada** | Os possuídos são fixos e ordenados: Artur, Luana, Ivo. Dentro do dia, o jogador escolhe por onde investigar e a quem entregar a lagarta. | **C** menor: 3 casos autorais, cerca de 9 missões, diálogos e sinais só para 3 possuídos. **S** sem sorteio, mas com gatilhos de missão. **L** já escrita. **A** pouco: o foco fica em ~10 moradores. |
| **B. Sistêmica** | Sorteio entre os 30 (menos idoso e visitantes), três alvos de vítima por possuído, matriz de sinais por morador. | **C** de 3 a 10 vezes maior: 30 conjuntos de sinais normal/possuído, 90 listas de vítimas, diálogos condicionais por morador. **S** sorteio, balanceamento e simulador de solucionabilidade. **L** a novela vira só ambientação. |
| **C. Híbrida** | Campanha escrita (A) no primeiro percurso. Modo sistêmico (B) desbloqueado depois, ou como pós-lançamento. | **C** como A no lançamento. **S** o sorteio entra depois, sem bloquear o core loop. Exige que dados e regras nasçam parametrizados desde a Fase 2. |

**Recomendação (`game-designer`).** **C**, com A como entrega. É o único caminho que permite provar o loop de dedução (risco nº 1 do roadmap) com 3 casos bem projetados antes de pagar o custo dos 30 moradores. O custo extra de C é manter regras e dados em formato orientado a dados, o que o roadmap já pede (princípio 5).

**Efeito em outras decisões.** A escolha A ou C torna as decisões 2 e 7 muito mais simples (a vítima e a exceção deixam de ser sorteadas). A escolha B torna a 4 mais crítica, porque o idoso passa a ser exclusão de um sorteio real.

- **Escolha:** C. Híbrida (campanha escrita Artur → Luana → Ivo no lançamento; modo sistêmico depois, sem bloquear o core loop).  **Data:** 2026-12-05  **Motivo:** provar o loop de dedução com 3 casos antes de produzir os 30 moradores; regras e dados parametrizados desde a Fase 2.  **Invalida:** `specs/009` (sorteio como regra única), seções "Ciclo diário" do GDD, fichas de possessão da Lore.

---

## 2. Persistência da morte

**Divergência.** O GDD diz que "as mortes alteram conversas e relações na vila" e que o fim do terceiro dia sem resolver reinicia a partida. A Lore reinicia o dia após falha e não ramifica o luto.

| Opção | Descrição | Impacto |
| --- | --- | --- |
| **A. Morte persistente** | A vítima do pôr do sol morre de fato. O dia seguinte começa com 32, depois 31. Diálogos e rotinas mudam. | **C** alto: variantes por morte (quem morre × quem sobra). **S** estado de partida persistente. Risco de estado inalcançável. **A** agendas com remoção de NPC. |
| **B. Reinício do dia** | Se o possuído não for curado, a partida volta ao amanhecer do dia. O jogador mantém o conhecimento. | **C** menor. **S** snapshot de início de dia. **L** alinhada. Perde o peso do luto. |
| **C. Híbrida por ato** | Falha reinicia o dia, mas cada **ato concluído** muda a vila definitivamente (a cura de Artur muda Rosa e Caio, por exemplo). | **C** médio. **S** snapshot mais estado de ato. Mantém consequência sem ramificação de luto. |

**Recomendação.** **B**, com os efeitos sociais da Lore (reações ao visitante) como estado de ato. Preserva a solucionabilidade garantida, reduz o conteúdo e mantém a sensação de consequência pelas curas bem-sucedidas. Se a decisão 1 for **B (sistêmica)**, reavaliar **A**.

**Nota de consistência.** Com a campanha em três dias e Ivo possuído no dia 3, a vitória "precoce" no dia 1 do GDD deixa de ser possível em A ou C da decisão 1; registrar se a vitória precoce se mantém.

- **Escolha:** A. Morte persistente.  **Data:** 2026-12-05  **Motivo:** peso da consequência; mantém o GDD v0.6 ("as mortes alteram conversas e relações").  **Invalida:** reinício de dia da Lore (`plano_missoes.md`, `continuidade`), cenas que supõem as mesmas pessoas vivas em todos os dias.
- **Consequências registradas (2026-12-05).** (a) Com campanha escrita (decisão 1), cada um dos 3 possuídos precisa de **lista de 3 vítimas autorais** (9 vítimas possíveis) e de variantes de diálogo e rotina para quem morre. (b) A decisão 7 deixa de ser delegável por inteiro: as listas dos 3 possuídos escritos entram agora. (c) É preciso um modo de recuperar a solucionabilidade quando uma morte tira uma fonte de pista: toda conclusão necessária tem rota que não passa por uma só vítima possível. (d) A vitória no dia 3 exige que a festa tenha participantes suficientes; mortes reduzem a lista de contribuintes. (e) O game over do GDD (fim do dia 3 sem resolver) continua e reinicia a partida.

---

## 4. Idoso que conheceu a bruxa

**Divergência.** O GDD exige que o idoso viva sozinho numa casa pequena e afastada e deixa a identidade em aberto. A Lore usa **Joaquim Neves** (72), que no GDD mora em A1 com Elisa, Mauro e Duda.

Candidatos do elenco atual (65 anos ou mais):

| Candidato | Casa hoje | Observação |
| --- | --- | --- |
| **Joaquim Neves**, 72 | A1 com Elisa (68), Mauro (43), Duda (14) | Lore já o usa (confirma o limiar, guarda a lista, esconde o segredo). Fala por estações e precisa de ajuda com datas, o que sustenta o "desacreditado". |
| **Vítor Gomes**, 65 | L3 com André (32) | Lore usa Vítor como quem "jamais foi escolhido" e cruza a enseada no epílogo, o que conflita com ele ser o idoso. |
| **Teresa Faria**, 67 | B3 com Clara (36) | Mulher; o GDD fala em "idosos homens" ao tratar da composição. Exigiria reescrever o papel de Teresa. |

**Recomendação.** **Joaquim**: o maior volume de Lore já depende dele (`plano_missoes.md`, `continuidade`, 03/04/05 do Snowflake). Efeito: A1 passa a ter Elisa, Mauro e Duda; Joaquim sai e ocupa uma casa própria (ver decisão 8). Ajustar a ficha de Elisa (as cenas em que "separa os objetos de Joaquim" passam a ocorrer à distância).

- **Escolha:** Joaquim Neves (72).  **Data:** 2026-12-05  **Motivo:** a Lore já depende dele; fala por estações e precisa de ajuda com datas, o que sustenta o "desacreditado".  **Invalida:** composição de A1, ficha e agenda de Joaquim, Elisa, Mauro e Duda, `world_*` de NPCs da A1, cenas da Lore em que Joaquim está em A1.

---

## 8. Posição e identidade da casa afastada

**Restrição.** São 12 casas. A casa do idoso é uma delas. Hoje L4 abriga só Cecília Moura (59), que mora sozinha.

| Opção | Descrição | Impacto |
| --- | --- | --- |
| **A. L4 vira a casa do idoso** | Joaquim ocupa L4; Cecília muda-se para outra casa (por exemplo, B3 com Teresa e Clara, ou A1 com os Neves). L4 já está no leste, afastada. | **A** mudança de 1 morador (Cecília) e de Joaquim. **C** nenhuma casa nova. Compatível com "12 casas". |
| **B. Casa nova afastada** | Uma das casas ocupadas por vários moradores é desmembrada (por exemplo, A1, que passa a abrigar só uma parte da família). | **A** várias fichas mudam. Mais arte e mais ajuste de mapa. |
| **C. Casa afastada na crista (mirante)** | Posição alta e isolada, longe do largo. | **C** reposicionar modelo e caminhos. Mais estranheza visual, mais custo de navegação. |

**Recomendação.** **A**, porque minimiza fichas alteradas e já usa a casa mais distante do largo. A posição final em mapa exige validação com a cena real (fora desta spec).

- **Escolha:** A. L4 vira a casa de Joaquim; Cecília Moura muda-se Cecília vai para a B3 com Teresa e Clara (decisão 8b, 2026-12-05).  **Data:** 2026-12-05  **Motivo:** menor número de fichas alteradas; L4 já é a casa mais afastada do largo.  **Invalida:** `Referencias/Documentos/PLANO_ILHA_E_VILAREJO.md` (se houver posição), spec de interiores, mapa de casas.

---

## 3. Nomes dos visitantes e protagonista

**Divergência.** O GDD deixa os três sem nome. A Lore usa **Nilo** (protagonista), **Lara** e **Breno**.

Mapeamento visual do GDD: protagonista de jaqueta azul e mochila; amiga de camisa coral e bolsa lateral; amigo de corta-vento verde e boné claro. Na Lore: Nilo (protagonista), Lara (distingue depoimento, boato e gravação), Breno (conhece o barco, rotas e calhas).

| Opção | Impacto |
| --- | --- |
| **A. Adotar Nilo, Lara e Breno** | Sem custo de arte. Lore mantém-se válida. Marcar como cânone no GDD. |
| **B. Outros nomes** | Reescrever a Lore (referências em ~10 arquivos). |
| **C. Protagonista sem nome** | Manter jogador-avatar. Perde a voz dos amigos e a Lore precisa de revisão. |

**Recomendação.** **A**. Opcionalmente, confirmar se o jogador pode escolher quem controla (hoje: só o protagonista).

- **Escolha:** A. Nilo (protagonista), Lara e Breno.  **Data:** 2026-12-05  **Motivo:** a Lore já os usa; sem custo de arte.  **Invalida:** nada.

---

## 5. Nome da bruxa e do vilarejo

**Bruxa.** Proposta da Lore: **Maura** (e Celina, figura do passado). O GDD não nomeia.

**Vilarejo.** Sem proposta. O GDD só chama de "o vilarejo / a ilha". O nome aparece em placa, caderno, diálogos e título de capítulo.

| Tema | Opção | Impacto |
| --- | --- | --- |
| Bruxa | A. Maura (Lore) | Sem custo. |
| Bruxa | B. Outro nome | Lore a revisar (15 arquivos). |
| Vilarejo | A. Sem nome oficial (sempre "a ilha") | Evita travar; nome vira detalhe do playtest. |
| Vilarejo | B. Nome agora | Exige proposta. O `game-designer` oferece 3 candidatos de tom pesqueiro. |

**Recomendação.** Bruxa **A (Maura)**. Vilarejo: **B**, escolher agora com 3 candidatos, porque aparece em UI e narrativa; é barato decidir cedo. Os candidatos entram na rodada de decisão.

- **Escolha:** bruxa = Maura; vilarejo = Ilha dos Trinta (nome do moodboard e do GDD).  **Data:** 2026-12-05  **Motivo:** aparecem em UI e narrativa; decidir cedo é barato.  **Invalida:** nada.

---

## 6. Acontecimento inicial e motivo para ficar

**Questão.** A chegada precisa gerar uma pergunta concreta antes do sobrenatural, e o jogo precisa justificar que os visitantes permaneçam. A Lore propõe: Artur conta a população, a vila marca Ivo para partir, e a pergunta é por que Ivo precisa deixar a família e por que Artur quer que saiam. O motivo para ficar combina o barco (Breno e Lara pernoitam a bordo) e a promessa de Nilo de ajudar Ivo.

| Opção | Descrição | Impacto |
| --- | --- | --- |
| **A. Adotar a abertura da Lore (M01)** | Pergunta humana (Ivo e a família), contagem de Artur, aviso de embarque, tira azul. | **C** já escrito. **S** poucas regras. |
| **B. Evento material** (ex.: barco preso na enseada, motor falha) | Impede a saída e justifica ficar. | **C** novo. Conflita com "podem voltar ao mar no próprio barco". |
| **C. Combinação** | A + um impedimento leve (maré, vento) que dá um pretexto para a primeira noite a bordo. | **C** pequeno. Mantém liberdade de partir. |

**Recomendação.** **A**, com a motivação de ficar centrada no vínculo com Ivo e Luana (escolha do jogador) e não em impedimento físico, para preservar o GDD ("Os visitantes ... podem voltar ao mar no próprio barco").

- **Escolha:** A. Abertura da Lore (M01); motivo para ficar = vínculo com Ivo e Luana, sem impedimento físico.  **Data:** 2026-12-05  **Motivo:** preserva o GDD (os visitantes podem voltar ao mar).  **Invalida:** `specs/009` (acontecimento inicial em avaliação).

---

## 7. Exceção que tira a própria vida e alvos das vítimas

**Questão.** O GDD manda definir uma pessoa que tira a própria vida e três alvos por possuído comum. A Lore não usa isso: com Artur, Luana e Ivo, as vítimas não são sorteadas.

| Opção | Impacto |
| --- | --- |
| **A. Delegar à Fase 1** (matriz de possessão) | Só vale se a decisão 1 incluir modo sistêmico (B ou C). Registrar o motivo. |
| **B. Definir agora** | Exige escolher a exceção e 3 alvos por morador (cerca de 27 listas). Alto custo e sem uso na campanha roteirizada. |
| **C. Suprimir** (campanha roteirizada pura) | Remove a regra do GDD. Exige reescrever o ciclo diário. |

**Recomendação (atualizada após as decisões 1 = C e 2 = A).** Nova opção **D**: definir agora só as **3 vítimas possíveis de cada possuído escrito** (Artur, Luana, Ivo: 9 listas) e a **exceção que tira a própria vida**, ou declará-la fora da campanha escrita; delegar ao modo sistêmico a matriz dos demais. A morte persistente torna essas listas parte do cânone do lançamento, e elas devem excluir o idoso e os três visitantes.

- **Escolha:** D, com remoção da exceção. Vítimas aprovadas em 2026-12-05: **Artur** → Raul Marçal, Lídia Pires, Marina Costa; **Luana** → Teresa Faria, Clara Faria, Joana Nogueira; **Ivo** → Dalva Seixas, Mauro Neves, Osvaldo Seixas (nenhuma inclui Joaquim, Nilo, Lara, Breno ou o próprio possuído). A **pessoa que tira a própria vida foi removida da história** por decisão do usuário, inclusive no modo sistêmico.  **Data:** 2026-12-05  **Motivo:** a morte persistente torna as vítimas parte do cânone; o tema da exceção foi retirado do jogo.  **Invalida:** `GDD.md` "Ciclo diário" (exceção removida), `specs/009` (spec e research citam a exceção), `specs/111` (research).
- **Casos limite herdados (a resolver na bíblia de mecânicas).** (1) Contagem do amanhecer: com mortes, a sequência 33/32/31 pode cair a 30 ou menos e cancelar a possessão; propor que a possessão escrita ignore o gatilho numérico. (2) Morte de Ivo sem cura no dia 3: game over ou festa ainda possível. (3) Variantes de reação para parentes (Nina, Bia, Nuno, Clara, Amélia, Rita, Bento, Duda, Dalva/Osvaldo).

---

## Itens que ficam para playtest ou decisão técnica

Não decididos aqui: duração real de cada dia, dificuldade e número de pistas por rota, alcance final das escolhas, formato final do caderno, plataformas, controles finais, versão do Unity e configuração final de renderização.

## Mapa de impacto (insumo T1)

| Tema | Arquivos que citam o termo |
| --- | --- |
| Idoso / Joaquim | `GDD.md`, `Lore/plano_missoes.md`, `Lore/continuidade_edicao_editorial.md`, `Lore/relatorio_edicao_editorial.md`, `Lore/snowflake/{00,01,02,03,04,05,07}`, `specs/009`, `specs/arquivo/110-lore-snowflake/research.md` |
| Sorteio e alvos | `GDD.md`, `Lore/plano_missoes.md`, `Lore/snowflake/{05,06,09}`, `specs/009/{spec,research,checklists}` |
| Reinício e morte | `GDD.md`, `Lore/plano_missoes.md`, `specs/009/{spec,plan,tasks,data-model,quickstart,contracts/web-mvp}` |
| Casa afastada | `GDD.md`, `Lore/relatorio_edicao_editorial.md`, `Lore/snowflake/00_brainstorms.json`, `specs/009/spec.md`, `docs/ROADMAP.md` |
| Nomes (Nilo, Maura) | `Lore/` inteira (plano, continuidade, jornada, snowflake 02–10) |
| Exceção que tira a própria vida | `GDD.md`, `specs/009/{spec,research}`, `specs/111-snowflake-iterativo/research.md` |

---

# Decisões pós-v0.7 (spec 160)

## P1. Contagem do amanhecer com morte persistente

**Problema.** O gatilho é "mais de 30 pessoas em terra ao amanhecer". Com 30 moradores, a possessão só ocorre se pelo menos um visitante estiver em terra. Se uma vítima morre, os 29 moradores restantes exigem **dois** visitantes em terra para chegar a 31. A Lore usa os visitantes a bordo como mecânica (dia 2 com só Nilo em terra, dia 4 com os três a bordo).

Contagem no amanhecer do dia 2, depois de **falha no dia 1** (uma morte):

| Visitantes em terra | Sem morte | Com 1 morte | Com 2 mortes | Possessão (gatilho numérico) |
| ---: | ---: | ---: | ---: | --- |
| 3 | 33 | 32 | 31 | sim |
| 2 | 32 | 31 | 30 | sim, sim, não |
| 1 | 31 | 30 | 29 | sim, não, não |
| 0 | 30 | 29 | 28 | não |

Cenário da Lore (dia 2: só Nilo em terra; dia 3: só Breno em terra): sem morte, 31 e 31, ambas possuídas. Com 1 morte no dia 1, 30 e 30, e **nenhuma** possessão: o jogador falha e o jogo fica mais fácil.

| Opção | Regra | Efeito |
| --- | --- | --- |
| **A. Gatilho numérico vale sempre** | A possessão ocorre só se houver mais de 30 em terra. | Falhar reduz a pressão (incentivo perverso); a ordem Luana → Ivo quebra, e a Lore deixa de funcionar. Exige reescrever os dias 2 e 3. |
| **B. Possessão escrita ignora o gatilho (Recomendada)** | Na campanha escrita, os possuídos seguem o roteiro. O gatilho numérico continua sendo a justificativa em cena (a vila acredita nele) e vale como regra no modo sistêmico. | Os três casos funcionam com qualquer número de mortes; a contagem aparece como pista, não como regra mecânica. Perde a ligação "visitantes aboard = seguro" nos dias 2 e 3, que passa a ser narrativa. |
| **C. Limite que desce com as mortes** | O limite deixa de ser 30 e passa a ser `30 − mortes` (a ilha "lembra" os que morreram). | Mantém a regra e a Lore; a contagem do cais precisa explicar o limite que desce, e o GDD precisa de uma nova frase de cânone. |

**Recomendação (`game-designer`).** **B.** Preserva a solucionabilidade e as três crises escritas, e evita o incentivo perverso. Para manter a coerência, a contagem do cais continua mostrando o número em terra como indício e o caderno marca quando o número "bate" ou "não bate" com a regra, um furo que o jogador pode investigar (pergunta aberta para a Fase 2).

- **Escolha:** B. A possessão escrita ignora o gatilho numérico; ele segue como crença da vila, indício no cais e regra do modo sistêmico.  **Data:** 2026-12-05  **Motivo:** preserva as três crises escritas e evita que falhar reduza a pressão.  **Invalida:** a leitura "visitantes a bordo = sem possessão" como regra mecânica nos dias 2 e 3 (continua como narrativa).

## P2. Ivo sem cura no dia 3

**Problema.** O GDD manda game over no fim do dia 3 sem resolver a maldição. A festa (M08) acontece à tarde e à noite do dia 3, e a quebra é confirmada no quarto amanhecer. Se Ivo não for curado até o pôr do sol, ele mata uma vítima (Dalva, Mauro ou Osvaldo).

| Opção | Regra | Efeito |
| --- | --- | --- |
| **A. Game over no pôr do sol** | Ivo sem cura encerra a campanha; reinício do dia 3 (ou da partida). | Simples e coerente com o GDD; a festa só ocorre com Ivo curado. A morte persistente perde sentido no dia 3. |
| **B. A festa continua possível (Recomendada)** | Ivo mata uma vítima; a possessão termina; a noite segue e a festa ainda pode ocorrer com os vivos que restarem. O game over só vem se a festa falhar até o fim do dia 3. | Consequência real da morte persistente; M08 precisa de variante ("luto na mesa") e a despedida de Ivo ganha um peso novo. |
| **C. Festa só no dia 3 até o pôr do sol** | A festa precisa terminar antes do pôr do sol; a falta de cura impede a festa. | Reduz a janela; exige reorganizar M08 (a Lore usa tarde e noite). |

**Recomendação.** **B.** Mantém a promessa da morte persistente também no último dia e dá ao jogador uma saída difícil, não um beco. O custo é uma variante de M08 e de reação das famílias A4 (Dalva, Osvaldo) e A1 (Mauro, Duda).

**Sub-regra a fixar na bíblia (sem decisão do usuário):** a possessão termina quando o possuído mata, e o possuído não sabe o que fez ("fora de cena").

- **Escolha:** B. A festa continua possível; game over só se a festa falhar até o fim do dia 3.  **Data:** 2026-12-05  **Motivo:** dá consequência real à morte persistente no último dia sem beco sem saída.  **Invalida:** a leitura de que Ivo não curado encerra a campanha; M08 precisa de variante de luto.
