# Lore de Freyja

Esta pasta organiza a autoria da história do jogo. O `GDD.md` continua sendo a fonte das decisões de Freyja; os arquivos daqui desenvolvem essas decisões em etapas, usando como referência o seu documento **Arreal – Snowflake** e adaptando o método ao jogo.

## Como usar

1. Leia `snowflake/00_brainstorm.json` e avance pelos arquivos numerados.
2. Trate os JSONs como documentos editoriais em evolução. Volte a etapas anteriores quando uma decisão nova alterar o resumo, o elenco ou as cenas.
3. Consulte `jornada_heroi.json` como mapa adaptável do arco do protagonista. Um estágio pendente não deve ser preenchido por suposição.
4. Atualize o GDD quando uma decisão de história for aprovada; até lá, mantenha novas ideias como proposta.

## Categorias e decisão

Cada afirmação preenchida aponta para uma fonte e usa uma categoria:

- `canone`: decisão confirmada no GDD.
- `crenca`: o que um personagem ou grupo acredita; não equivale necessariamente à verdade.
- `depoimento`: informação atribuída a uma testemunha ou fonte dentro da história.
- `hipotese`: explicação ainda não confirmada.
- `proposta`: ideia editorial a avaliar.
- `pendencia`: decisão que ainda não foi tomada.

O campo `estado_decisao` aceita `confirmado`, `em_avaliacao` e `nao_definido`. Não converta proposta, crença, depoimento ou hipótese em cânone sem aprovação e atualização da fonte de decisão.

## Arquivos

| Arquivo | Etapa |
|---|---|
| `00_brainstorm.json` | Temas, imagens e sementes narrativas |
| `01_resumo.json` | Premissa central curta |
| `02_estrutura.json` | Cenário, arranque, três picos e final |
| `03_personagens.json` | Elenco e papéis dramáticos |
| `04_sinopse.json` | Síntese inicial do conto |
| `05_fichas_personagens.json` | Objetivo, motivação, obstáculo, aprendizado e ponto de vista |
| `06_cenas.json` | Lista de cenas |
| `07_cenas_detalhadas.json` | Objetivo, conflito e resultado de cada cena |
| `../jornada_heroi.json` | Movimentos e estágios da jornada |

Cada JSON usa o envelope `versao_esquema`, `etapa`, `estado`, `fontes` e `conteudo`. Afirmações narrativas incluem `texto`, `categoria`, `estado_decisao` e `fontes`, conforme `specs/110-lore-snowflake/data-model.md`.
