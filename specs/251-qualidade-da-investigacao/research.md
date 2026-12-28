# 251 · Decisões da revisão

O [playtest](../../PLAYTEST-QUALIDADE.md) ocorreu em `72d49170`. A inspeção de `main` em `31d8ddc1` é documental. A versão integrada inclui 248, 249, as vozes da 250 e a espera de Lara pela passagem da patrulha. Os achados precisam de nova reprodução nessa versão.

| Casos | Evidência e decisão | Alternativa descartada |
|---|---|---|
| 1 | O foco pula o retângulo interno e `ClosePlan` zera a seleção. Confirmar pela linha e restaurar pela chave do item. | Mudar a geometria de navegação de todas as telas por causa da bolsa. |
| 2 | `LureMission.Compare` escreve “hoje” em duas saídas. Datar o conteúdo e manter a hora de descoberta de `RegisterEntry`. | Recalcular o registro histórico com o total atual, que muda de novo no desembarque. |
| 3 | A ação de deixar a fruta acompanha Nilo a distância zero. `PlayerInteractionPrompt` já prioriza uma inspeção autorizada. Resolver a disputa na seleção entre tarefa e pista. | Aumentar o raio do rastro ou mudar a prioridade global de pessoas e objetos. |
| 4 | `Follow` pode ser chamado com o Dia 1 ainda ativo ao encerrar a isca. A dica depende de Caio e do último assunto. Encerrar pelo evento de fim do dia e escolher a dica pelo estado da busca. | Limpar o caderno inteiro ou exigir Caio para prosseguir. |
| 5 | Em `main`, `OpenExchange` já encurta a apresentação no luto. A visita ainda indica a casa mesmo durante o trabalho de Inês. Conferir a fala antes de tocar nela e corrigir a orientação. | Impedir as visitas da enfermeira ou abrir casas particulares. |
| 6 | `E01` é o aviso. `E05` registra Nuno. A confirmação de Luana ao ver o papel já existe como fala. Dar a ela origem própria e derivar o conhecimento dos depoimentos. | Reutilizar a fala de Nuno como se viesse de Luana ou antecipar o significado de `M03_Visto`. |
| 7 | `FirstMissionGuide` pode liberar Nuno antes das 9h. A primeira solicitação normalmente traz um comentário. Usar a situação dele ao pedir ajuda. | Fixar o destino por hora ou inverter todas as dicas do jogo. |
| 8–11 | A câmera, a iluminação, os gestos e as rotinas mudam juntos. Comparar os mesmos momentos na câmera do jogo e ajustar apenas o elemento que encobre a informação. | Mudar a câmera fixa, trocar modelos, alterar o tempo do resgate ou a dificuldade da perseguição. |

O depoimento de Luana é uma confirmação da autoria. O fato de o visto significar recebimento continua sendo assunto de Nuno. Preservar os motivos já existentes para voltar a ele.
