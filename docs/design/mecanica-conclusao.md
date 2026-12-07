# Mecânica de pistas, mentira e conclusão

*Spec 161 · v0.1 · 2026-12-05 · Aprovada pelo usuário em 2026-12-05 ("adotar a proposta completa"). Complementa `docs/design/biblia-mecanicas.md` (§5 caderno, §6 diálogo). As referências abaixo vêm de memória (Golden Idol, Obra Dinn, Lucifer Within Us, The Forgotten City, Paradise Killer) e não foram reverificadas em vídeo; ver `docs/research/referencias-jogos-investigativos.md`.*

## 1. As pessoas mentem? Sim, de quatro jeitos

Cada **depoimento** tem um tipo de confiabilidade, autoral e invisível ao jogador. Observações (fatos) são sempre verdadeiras.

| Tipo | Significado | Exemplo no Dia 1 |
| --- | --- | --- |
| `true` | Diz o que sabe, como sabe | Nuno: o visto registra a entrega do aviso |
| `belief` | Acredita em algo falso | Rosa: "foi o galo que cantou" |
| `omission` | Não diz o que dói | Joaquim sobre o segredo; Rosa sobre o medo de Artur |
| `protective_lie` | Nega para proteger alguém | Caio: "meu pai só está cansado" |
| `opinion` | Interpreta como fato | Nuno: "se tem visto, Ivo aceitou" |

Possessão **não** é mentira: é mudança de comportamento (matriz de sinais). O jogador distingue "mentiu" de "está possuído" pela diferença entre um morador que muda de rotina (sinal) e um que diz algo que o fato desmente (contradição).

## 2. Contradição e confronto

- Cada afirmação (`claim`) tem `true: true/false`. Um depoimento `belief`, `protective_lie` ou `opinion` assevera uma afirmação **falsa**.
- Uma afirmação falsa lista as pistas que a **refutam** (`refutedBy: [ids]`), que são fatos observados ou depoimentos `true`.
- No caderno, **Confrontar** duas peças devolve um de três resultados: **«Contradiz»** (uma peça refuta a outra; o texto cita as fontes: "Rosa disse X, mas o caderno mostra Y"), **«Apoia a mesma leitura»** (ambas estão numa alternativa de uma hipótese) ou **«Nada a concluir»**.
- Uma peça contradita fica **sinalizada** no caderno ("conflita com …"), mas **nunca** removida nem rotulada de mentira.

## 3. Concluir é provar

Referência de dedução com prova (*Golden Idol*, *Obra Dinn*): o jogo só aceita uma hipótese se as peças marcadas a **sustentam**.

- **Hipótese** = frase de conclusão (ex.: "Artur não está em si") + alternativas de sustentação (listas E de pistas, OU entre listas), como no grafo.
- Aceita se alguma alternativa está contida nas peças marcadas **e** nenhuma peça marcada está sinalizada como refutada.
- Usar um depoimento `belief/lie/opinion` como prova não sustenta; a mensagem diz "uma das peças não confere", sem dizer qual.
- Hipótese aceita fica registrada; o jogo não "vence" por isso (ver §4).

## 4. Acusar com prova (entrega da lagarta)

- Entregar a lagarta exige escolher **a pessoa** e, opcionalmente, **peças** que a sustentam.
- A pessoa é **sustentada** se as peças marcadas incluem pelo menos 2 sinais (`signOf: <pessoa>`) de origens distintas, nenhum refutado.
- **Sustentada e certa:** cura. **Não sustentada e certa:** cura também, mas o log registra `chute` (para o playtest medir sorte × dedução). **Errada** (sempre não sustentada, pois só Artur tem sinais no Dia 1): a lagarta escapa e custa `clock.wrongDeliveryCost` (padrão 3 ações, a calibrar).
- Efeito: a força bruta deixa de ser barata (cada erro custa 3 + 1 ação para pegar a lagarta de novo).

## 5. Diálogo

Dois verbos, como em *The Forgotten City* (mostrar objetos destrava falas) e *Lucifer Within Us* (confrontar relatos).

| Verbo | Efeito | Custo |
| --- | --- | --- |
| **Perguntar** | Abre o assunto liberado pelas pistas conhecidas; gera depoimento | 1 ação |
| **Mostrar** | Apresenta uma peça do caderno ao interlocutor; a reação depende do tipo: nega, esquiva, admite ou muda de assunto; pode gerar nova pista (a correção) | 0 ações |

Falas curtas (até 3 por interação); sem árvore longa; sem "pressionar" no protótipo.

## 6. Aplicação ao Dia 1

Novas pistas (propostas de autoria, marcadas `author_proposal` no texto):

| Id | Fonte | Tipo | Afirmação | Refutada por |
| --- | --- | --- | --- | --- |
| E26 | Rosa | `belief` | O galo cantou e foi isso que levou Celina | E04 (caderno com a contagem), E16 (registro de quem ficou a bordo) |
| E27 | Caio | `protective_lie` | O pai só está cansado | E12 (mudança de Artur), E11 (folha rasgada) |
| E28 | Nuno | `opinion` | Se tem visto, Ivo aceitou partir | E29 |
| E29 | Luana | `true` | O pai assinou porque a vila pediu, não porque aceitou | — (fato que refuta E28) |

Reações a **Mostrar** (grátis):

- Mostrar **E23** (Rosa percebeu que ele deixou a rotina) a **Caio** → Caio admite e gera **E22** (agora E22 exige E23 como prova mostrada, em vez de ser uma pergunta direta).
- Mostrar **E04** a **Rosa** → Rosa admite que a contagem não bate com o galo (nenhuma pista nova; registra a contradição).
- Mostrar **E29** a **Nuno** → Nuno concede que o visto só prova a entrega.

Sinais de acusação (`signOf: artur`): E12, E11, E22, E23.

## 7. O que muda no motor e no grafo (a implementar)

| Item | Mudança |
| --- | --- |
| `evidence` | campos opcionais `reliability` (para depoimentos) e `signOf` |
| `claims` | campo opcional `refutedBy: [evidenceIds]` |
| `investigation.mjs` | `confront(data, state, a, b)` → `contradicts` / `supports` / `nothing`; `canAccuse(data, state, personId, evidenceIds)` |
| `day.mjs` | `deliver` recebe `supported`; entrega errada custa `wrongDeliveryCost` (padrão 3); log registra `chute` |
| Grafo | E26 a E29, `refutedBy`, `signOf`; o verificador acusa pista refutada usada como única fonte de uma conclusão |
| Texto | falas das 4 novas pistas, 3 reações de «Mostrar», tipo de confiabilidade em cada depoimento |
| UI | abas Fatos/Depoimentos/Hipóteses com sinal de conflito; Confrontar com resultado «Contradiz»; entrega com escolha da pessoa e das peças |

## 8. Perguntas de playtest

O jogador percebeu que alguém mentiu? Quem ele acha que mentiu e por quê? Acusou com prova ou por chute? Quantas vezes errou a entrega? Em que momento teve certeza de que Artur estava possuído?
