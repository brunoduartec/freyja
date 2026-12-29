# 251 · Plano de qualidade da investigação

**Branch** `251-qualidade-da-investigacao` · [Spec](spec.md) · [Decisões](research.md) · [Estados](data-model.md) · [Interações](contracts/interacoes.md) · [Aceite](quickstart.md)

## Base e restrições

A 251 nasceu em `72d49170`, versão do [playtest](../../PLAYTEST-QUALIDADE.md). A `main` local em `31d8ddc1` já contém esse histórico, a abertura 248, a patrulha 249 e as vozes 250. Antes de implementar, preservar a proposta e os arquivos locais, incorporar a base integrada na 251 e conferir o apontamento de `.specify/feature.json`. Não reimportar as três entregas separadamente. Reproduzir os casos que mudaram, sobretudo Inês e a chegada ao cais.

Unity 6000.3.25f1, C#, Built-in, Input System e interface IMGUI na Ilha_Principal. Código em `Freyja/Assets/_Project/Scripts/Prototype/`, regras em `Missions/`, encenação em `Cinematics/` e testes em `Editor/` sob essa raiz. Reaproveitar os estados de sessão, ações e clipes existentes. Sem novas dependências, cena, salvamento ou buscas pela ilha inteira a cada quadro.

## Entregas avaliáveis

| Prioridade | Escopo | Decisão técnica e saída |
|---|---|---|
| Alta · US1 | Bolsa | Unificar a ação da linha com Examinar e restaurar foco por item. Primeiro incremento jogável, independente da campanha. |
| Alta · US2–4 | Do cais à manhã seguinte | Datar o documento sem mudar o relógio. Arbitrar localmente E15 contra a fruta. Derivar dicas da caça e fechar a instrução na virada. Validar em conjunto com e sem perda. |
| Média · US5–7 | Visita, autoria e orientação | Usar a rotina de Inês e Nuno. Distinguir o pedido de ajuda do comentário espontâneo. Condicionar a fala de Nilo ao depoimento recebido. Manter as vozes atuais e deixar a nova mecânica de reações fora da entrega. |
| Média · US8–10 | Chuva, corda e perda | Separar transição visual de progressão. Sincronizar gesto, legenda e resultado da onda. Compor o plano da cadeira por fachada. Validar também ao pular cenas. |
| Acabamento · US11 | Objetos e patrulha | Ajustar os momentos de contato e a defasagem visual dos agentes. Conferir o movimento antes e depois, inclusive nas tomadas que compartilham os gestos. |

## Limites e validação

A constituição continua atendida no desenho. A vila mantém 30 moradores e a campanha preserva os resultados da contagem e do sorteio. Observações, depoimentos e hipóteses ficam separados. A confirmação visual exige câmera real, rostos e pistas legíveis no estilo low poly. A referência de cânone é o GDD, inclusive para visitas domiciliares e possessão.

Em cada entrega, verificar compilação e Console, executar as regras afetadas e o trecho de Play Mode correspondente. Registrar versão e provas em [tarefas](tasks.md). Ao final, verificar o fluxo cruzado, o teste de estreia e a integração conforme o [roteiro](quickstart.md).
