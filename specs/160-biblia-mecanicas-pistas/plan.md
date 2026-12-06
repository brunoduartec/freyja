# Plano · 160 Bíblia de mecânicas e grafo de pistas do Dia 1

**Spec** [spec.md](spec.md) · **Natureza** só documentação, dados de design e um script de verificação. Nenhum arquivo em `Freyja/` muda (SC-005).

## Abordagem

1. **Levantamento** — ler `GDD.md` v0.7 (ciclo diário, fichas e sinais de possessão), `Lore/plano_missoes.md` (M01–M04), `Lore/continuidade_edicao_editorial.md` e `specs/009-sistema-misterio/{data-model,research,contracts}`. Extrair: conclusões necessárias do Dia 1, pistas candidatas com fonte e natureza, regras já decididas.
2. **Pendências do cânone** — `game-designer` redige as opções (contagem do amanhecer; Ivo sem cura no dia 3) com tabela numérica por cenário e recomendação. Rodada de decisão com o usuário antes de fechar a bíblia (T3). Resultado em `docs/canon/decisoes-v0.7.md` (seção "Decisões pós-v0.7") e GDD v0.7.1.
3. **Bíblia** — `docs/design/biblia-mecanicas.md`, uma seção por sistema (estados → transições → casos de borda → exemplo numérico), já com as decisões do passo 2.
4. **Grafo do Dia 1** — `docs/design/grafo-pistas-dia1.json` no contrato da spec 009 (evidência atômica com `origin_id`, hipótese, alternativas E/OU) e leitura humana em `docs/design/grafo-pistas-dia1.md`. Cada conclusão necessária com 2 ou mais rotas de fontes distintas.
5. **Verificador** — `Tools/Design/verify_clue_graph.py` (Python 3, só biblioteca padrão). Entrada: o JSON do grafo e a lista de vítimas possíveis. Saída: JSON mínimo (`status`, conclusões com menos de 2 rotas, pistas inacessíveis, ciclos, pistas cuja única fonte é vítima possível) e código de saída ≠ 0 em falha.
6. **Matriz e UX** — `docs/design/matriz-sinais-dia1.md` (sinal normal × possuído para Artur, Rosa, Caio, Raul, Nuno e Luana, derivado das fichas do GDD) e `docs/design/fluxos-ux.md` (wireframes em texto).
7. **Encaminhamento** — registrar em `specs/backlog/` o protótipo e o playtest do Dia 1 e a pesquisa de referências (FR-006).

## Decisões de método

- **Formato único com a 009.** Não criar esquema novo; estender só com campos exigidos pelo v0.7 (por exemplo `possible_victim_of` na fonte) e documentar a extensão.
- **Fato, depoimento e hipótese** são classes separadas em cada pista, com a fonte registrada. A verdade autoral não aparece no texto exibido antes da descoberta.
- **Rotas independentes** significam fontes (`origin_id`) distintas, e não apenas caminhos diferentes até a mesma fonte.
- **Vítimas de Artur** (Raul, Lídia, Marina) não podem ser fonte única de conclusão necessária em nenhum dia; o verificador recebe essa lista como parâmetro.
- **Sem execução em Unity.** O grafo e a bíblia são lidos por humanos e pelo verificador; a integração com o jogo é uma spec posterior.

## Verificação

- `python3 Tools/Design/verify_clue_graph.py docs/design/grafo-pistas-dia1.json` retorna `status: ok` (SC-002 e SC-003).
- Teste do verificador com um grafo de exemplo defeituoso (rota única, ciclo, pista inacessível) que deve falhar com a mensagem correta.
- Revisão cruzada por leitor independente (`validator`): aplicar a bíblia a 3 cenários numéricos e descrever a rota até a cura de Artur sem receber a resposta (SC-001 e SC-004).
- `git diff --stat main` sem caminhos em `Freyja/` (SC-005).

## Delegação

Sessão principal levanta e conduz as decisões. `game-designer` redige as opções (T2), a bíblia (T4), o grafo (T5) e a matriz e os fluxos (T7). `implementer` escreve só o verificador (T6). `validator` faz a revisão independente (T9). Uma tarefa por vez; cada delegação fecha ao receber a resposta.

## Riscos

- O Dia 1 pode não ter segunda rota para alguma conclusão. Registrar a lacuna e propor a pista que falta, sem alterar a Lore.
- As decisões da contagem do amanhecer e de Ivo sem cura podem mexer em M07–M08; esta entrega registra o impacto, sem reescrever os dias 2 e 3.
