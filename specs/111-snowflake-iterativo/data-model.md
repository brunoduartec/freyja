# Modelo de Dados Narrativo

Os documentos são arquivos editoriais versionados, não conteúdo de runtime. Todos os JSONs usam UTF-8 e um envelope comum:

| Campo | Regra |
|---|---|
| `versao_esquema` | Versão do formato, inicialmente `2.0.0`. |
| `etapa` | ID estável e nome da etapa Snowflake. |
| `estado` | `rascunho`, `em_andamento`, `pendente` ou `completo`. |
| `fontes` | GDD, material autoral, brainstorms ou IDs usados como origem. |
| `derivado_de` | Lista de IDs que alimentam este conteúdo. |
| `expansao` | O que esta etapa acrescenta, aprofunda ou altera. |
| `estado_revisao` | `atual` ou `revisar`, para indicar dependências desatualizadas. |
| `conteudo` | Dados próprios da etapa. |

## Registro de brainstorms

`00_brainstorms.json` contém decisões `D-###`. Cada decisão possui pergunta, escopo, fonte/limites canônicos e alternativas em ordem estável. Uma alternativa possui ID, `ordem`, texto, motivo de rejeição/seleção, categoria e estado. Alternativas 1 e 2 recebem obrigatoriamente `descartada_primeiras_duas`; nenhuma delas pode ser referenciada por etapas posteriores. Uma candidata de ordem maior pode ser `selecionada` somente depois das verificações de consistência e duplicidade. Uma decisão pode ter somente uma alternativa selecionada.

## Etapas Snowflake

1. **Frase**: declara premissa e aponta a decisão selecionada que a sustenta.
2. **Parágrafo**: expande em cenário, arranque, três picos dramáticos e final.
3. **Personagens**: identifica protagonista e elenco com arco resumido, incluindo objetivo, motivação, conflito e mudança esperada.
4. **Sinopse de uma página**: cada parágrafo expande uma parte identificável da estrutura do passo 2.
5. **Sinopses de personagem**: recontam linhas dramáticas pelo ponto de vista, ligadas a personagens e parágrafos existentes.
6. **Sinopse expandida**: aprofunda os parágrafos e fios de personagem sem introduzir fatos sem decisão ou brainstorm.
7. **Fichas de personagem**: desenvolvem história, traços, objetivos, motivação, conflito e mudança de cada personagem principal.
8. **Lista de cenas**: uma entrada por cena, com ponto de vista, objetivo e IDs de origem.
9. **Detalhe de cena**: cena pró-ativa: objetivo/conflito/reviravolta; cena reativa: reação/dilema/decisão.
10. **Rascunho**: prosa integral da narrativa, segmentada por cenas e rastreável a IDs.

## IDs e proveniência

- Decisões: `D-001`, `D-002`…; ideias dentro delas: `D-001-I1`, `D-001-I2`…
- Conteúdos expandidos: IDs estáveis por arquivo, por exemplo `S1-PREMISE`, `S2-BEAT-01`, `S4-PAR-01`, `S8-SCENE-01`.
- Cada unidade de texto inclui `categoria`, `estado_decisao`, `fontes` e `derivado_de` quando aplicável.
- Categorias: `canone`, `crenca`, `depoimento`, `hipotese`, `proposta` e `pendencia`.
- Estados: `confirmado`, `em_avaliacao`, `nao_definido`, `descartado` e `selecionado`.
- Alterações em origem marcam dependentes diretos e transitivos como `revisar`; só voltam a `atual` depois de revisão explícita.

## Jornada do Herói

`jornada_heroi.json` referencia IDs de personagem, decisão, estrutura e cena. Cada estágio pode mapear a múltiplos elementos, permanecer opcional, ou ser marcado como sem função na história. Não deve conter eventos exclusivos não presentes no brainstorm e nas expansões.

## Leitor local

Todos os personagens citados no conto incluem `portrait` com caminho do asset e estado visual. As 16 pessoas das famílias revistas usam cópias das poses aprovadas em `Lore/assets/referencias-familias/`; os demais usam retratos conceituais em atlas e Maura tem retrato conceitual próprio. As seis famílias seguem `specs/arquivo/010-diversidade-visual-moradores/`. `reader.js` carrega os JSONs de personagem, ficha e conto; `index.html` apresenta os retratos e a história na mesma página. A página não duplica o texto final e requer HTTP local para carregar os JSONs.

## Regras de consistência

- O GDD permanece fonte das decisões de jogo; material inventado é proposta de Lore.
- A crença de um morador não altera a verdade canônica.
- Ideias descartadas não podem ser referenciadas por sinopse, personagem, cena, jornada ou conto.
- Arquivos pendentes também precisam ser JSON válido.
