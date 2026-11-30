# Quickstart — Verificar o Snowflake Iterativo

1. Abra `Lore/README.md` e consulte a sequência formal, a convenção de brainstorming e o comando para abrir o leitor local.
2. Escolha uma decisão usada pelo conto e localize-a em `Lore/snowflake/00_brainstorms.json`.
3. Confirme que as ideias de ordem 1 e 2 estão descartadas, têm justificativa e não aparecem em referências downstream.
4. Siga os IDs desde a ideia selecionada à frase, parágrafo, personagens, sinopses, fichas, cenas e trecho do conto.
5. Modifique uma decisão num rascunho de revisão e confirme que os documentos dependentes ficam marcados `revisar`.
6. Sirva a raiz do repositório por HTTP local e abra `/Lore/`; confira os retratos e leia a história completa.
7. Leia `Lore/snowflake/10_conto.json` do começo ao fim e compare cada cena com a sinopse e a lista de cenas.
8. Abra `Lore/jornada_heroi.json` e confirme que cada estágio aponta para elementos existentes ou declara por que não se aplica.

## Verificação final da entrega

- Validar todos os JSONs com um parser padrão.
- Conferir unicidade dos IDs e que cada `derivado_de` aponta para um ID existente.
- Conferir a ordem de brainstorm para cada decisão inventada usada no conto.
- Conferir que nenhuma ideia descartada reaparece no conteúdo selecionado.
- Conferir que fatos, crenças, hipóteses e propostas mantêm fonte e classificação distintas.
