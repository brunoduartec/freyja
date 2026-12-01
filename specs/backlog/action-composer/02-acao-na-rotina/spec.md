# Spec proposta AC-2 — Ação na rotina do NPC

**Criada:** 01/12/2026 · **Estado:** rascunho de backlog, não aprovado · **Origem:** prompt 08.5 · **Depende de:** AC-1.

## Problema

As ações do Studio já são importadas e executadas no Unity, mas só por fixture de teste. Para o Studio produzir conteúdo de jogo, uma ação importada precisa ser **atribuída pelo Schedule Editor existente** e executada pela rotina real, por mais de um NPC, sem classe C# por ação.

## Histórias

### H1 — Atribuir uma ação a uma atividade da agenda (P1)

O autor importa uma ação, abre o Schedule Editor atual e a escolhe para uma atividade de um NPC. Em Play Mode, o NPC chega ao local pela navegação existente, executa a ação e passa à atividade seguinte.

**Aceitação:**
1. Reimportar a mesma revisão não duplica assets nem altera a atribuição; revisão nova mostra diff antes de aplicar.
2. A atribuição não exige migração do Schedule Editor nem nova classe por ação.
3. Referência inválida ou importação incompatível não deixa mudança parcial; há instrução de rollback.

### H2 — Casos reais de produção (P1)

Pelo menos um caso sequencial e um com loop e prop rodam na Ilha: coletar água (pegar/segurar/soltar), varrer (loop com vassoura) ou pescar (entrada/espera/saída), conforme assets disponíveis. Falta de clip ou asset usa substituto já presente e fica registrada.

**Aceitação:**
1. Dois NPCs humanoides compatíveis executam a mesma ação ao mesmo tempo sem compartilhar estado.
2. Troca de rotina, falha, desativação e destruição do NPC limpam prop, reserva e Animator de forma idempotente.
3. Ações legadas (água e pesca atuais) continuam funcionando.

### H3 — Equivalência preview × Unity (P2)

Relatório compara poses e posição do prop em instantes correspondentes (preview Three.js e Unity), com as tolerâncias aprovadas na R1 (5 mm / 1° / 1%) ou outra justificada antes do teste, e capturas lado a lado.

## Regras

- Não importar GLBs de preview como assets de jogo; o jogo usa os assets originais.
- Estado de execução por NPC, nunca no asset compartilhado.
- Navegação, reserva e alinhamento continuam nos sistemas existentes; ponto de interação só se já configurado.
- Fonte de verdade das ações geradas e tratamento de edição manual definidos no plano.

## Fora de escopo

Editor de pontos de interação, migração de agendas, pesca/captura real, economia, narrativa, deslocamento entre fonte e casa como funcionalidade pronta.

## Critérios de sucesso

- **SC-1**: ação criada no Studio, importada 2×, atribuída e executada por rotina em Play Mode.
- **SC-2**: um caso sequencial e um com loop+prop executados por dois NPCs simultâneos sem resíduos.
- **SC-3**: relatório de equivalência com valores medidos, capturas e limites; bloqueios declarados, não tratados como sucesso.
