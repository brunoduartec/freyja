# Pesquisa — Base de Lore em Snowflake

## Decisões

- **Referência Snowflake:** usar a sequência registrada em `Arreal – Snowflake` como modelo editorial local: brainstorm, resumo, estrutura com cenário/arranque/picos/final, personagens e sinopse. Complementar com os passos posteriores do Snowflake de Randy Ingermanson para sinopse expandida, fichas e lista/detalhe de cenas.
- **Referência de Jornada:** registrar a Jornada do Herói como mapa adaptável dividido em partida, iniciação e retorno, associando estágios a fatos aprovados quando houver suporte; não preencher estágios à força.
- **Cânone:** usar `GDD.md` como fonte de decisões e manter separados verdade da maldição, crenças dos moradores, depoimentos, hipóteses e propostas/questões em aberto.
- **Formato:** manter um JSON por etapa editorial; usar um envelope consistente (`versao_esquema`, `etapa`, `estado`, `fontes`, `conteudo`) para que arquivos vazios ou parcialmente desenvolvidos continuem legíveis e válidos.
- **Destino:** manter os materiais em `Lore/`, na raiz, sem importar textos como assets Unity ou editar o GDD nesta entrega.

## Base pesquisada

- O documento do usuário `Arreal – Snowflake` (Google Drive) tem “Passo 0: Brainstorm”, “Passo 1: Resumo”, “Passo 2” com cenário, arranque, três picos dramáticos e final; combina “Passo 3 e 5” em perfis com função, objetivo, motivação, obstáculo, aprendizado e ponto de vista; e registra a sinopse geral como “Parte 4”.
- Randy Ingermanson descreve uma expansão iterativa: frase-resumo, parágrafo, personagens, sinopse de uma página, expansões posteriores, fichas de personagem e lista de cenas; as etapas podem ser revisitadas. Fonte: [The Snowflake Method for Designing a Novel](https://www.advancedfictionwriting.com/articles/snowflake-method/).
- A Joseph Campbell Foundation apresenta o monomito como uma estrutura com variações e destaca partida, iniciação e retorno. Fonte: [Joseph Campbell and the Hero’s Journey](https://www.jcf.org/learn/joseph-campbell-heros-journey).

## Alternativas consideradas

- **Um único JSON:** rejeitado porque dificultaria a evolução separada das etapas, personagens e cenas, em desacordo com o uso incremental solicitado.
- **Preencher todos os estágios da jornada agora:** rejeitado porque acontecimentos iniciais, permanência dos visitantes, identidade do idoso e outros elementos continuam abertos no GDD.
- **Criar cenas e arcos novos por extrapolação:** rejeitado para a primeira base; não há aprovação para adicionar fatos novos ao cânone.
