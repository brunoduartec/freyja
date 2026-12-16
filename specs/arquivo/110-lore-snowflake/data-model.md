# Modelo de Dados Narrativo

Os arquivos da Lore são documentos editoriais independentes, não dados de runtime. Cada JSON usa UTF-8 e o envelope comum:

| Campo | Tipo | Regra |
|---|---|---|
| `versao_esquema` | string | Versão do formato do arquivo, inicial `1.0.0`. |
| `etapa` | string | Identificador de etapa ou estrutura. |
| `estado` | enum | `rascunho`, `em_andamento` ou `pendente`. |
| `fontes` | lista | Caminhos e referências que sustentam o conteúdo. |
| `conteudo` | objeto ou lista | Dados específicos da etapa. |

## Categorias para afirmações

Cada afirmação tem `texto`, `categoria`, `estado_decisao` e `fontes`.

- `categoria`: `canone`, `crenca`, `depoimento`, `hipotese`, `proposta` ou `pendencia`.
- `estado_decisao`: `confirmado`, `em_avaliacao` ou `nao_definido`.
- `fontes`: caminho de origem e, quando útil, seção ou trecho.
- Crença de personagem não altera a verdade canônica; proposta e pendência não podem ser apresentadas como confirmadas.

## Arquivos Snowflake

- `00_brainstorm.json`: sementes e temas do GDD, separados por categoria.
- `01_resumo.json`: ideia central atual, com elementos confirmados e pendências visíveis.
- `02_estrutura.json`: cenário, arranque, picos dramáticos e final, registrando lacunas.
- `03_personagens.json`: elenco e função narrativa já descrita no GDD; nomes ainda desconhecidos dos visitantes permanecem sem inventar.
- `04_sinopse.json`: sinopse inicial baseada na visão e nos eventos aprovados, sem completar as decisões abertas.
- `05_fichas_personagens.json`: objetivo, motivação, obstáculo, aprendizado e ponto de vista, mantendo campos sem definição como pendentes.
- `06_cenas.json`: lista inicial de unidades de cena existentes no GDD, podendo estar pendente até decisão da abertura.
- `07_cenas_detalhadas.json`: estrutura para objetivo, conflito e resultado; fica pendente quando não há cena aprovada.
- `jornada_heroi.json`: movimentos partida/iniciação/retorno, estágio, evento relacionado e estado de decisão.

## Relações e limites

As afirmações podem ser reutilizadas em diferentes etapas por identificador local, mas o texto de uma hipótese não é fonte para confirmar outra. O GDD continua sendo fonte de decisões do jogo. Nenhuma alteração no cânone é feita ao criar estes documentos.
