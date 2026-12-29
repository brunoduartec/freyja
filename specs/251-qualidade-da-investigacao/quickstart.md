# 251 · Roteiro de validação

## Preparar

Na branch 251 com a base integrada, confirmar o caminho do Editor 6000.3.25f1, a cena Ilha_Principal e o estado inicial do Console. A partir da raiz, com o Editor fora do Play Mode, usar um filtro de classe para a etapa em curso e o namespace abaixo para a passagem final.

```sh
export UNITY_PROJECT_PATH="$PWD/Freyja"
rtk proxy unity command --caller plugin --skill unity-pipeline editor status
rtk proxy unity command --caller plugin --skill unity-pipeline console status
rtk proxy unity command --caller plugin --skill unity-pipeline test run --mode editor --filter Freyja.Prototype.Tests
rtk proxy unity command --caller plugin --skill unity-pipeline editor.playmode start
```

Em cada caso interativo, repetir com teclado e com controle conforme o [contrato](contracts/interacoes.md). Para isolar estados, usar os atalhos de missão já disponíveis em F3 e documentar qualquer simulação. Nos testes de virada, atravessar o pôr do sol pela campanha. Não simular a virada apenas trocando o número do dia.

## Casos independentes

| Caso | Preparação e ação | Resultado esperado |
|---|---|---|
| US1 | Receber o chapéu de Tomás. Examinar duas vezes, sozinho e no fim de uma lista rolável. Voltar e selecionar um item sem ação. | Uma planta, um registro, foco e rolagem recuperados. Conferir também o clique. |
| US2 | Ler E11 no Dia 1. Em partidas distintas comparar no mesmo dia e só no Dia 2, com e sem perda. Voltar ao livro. | Documento da chegada com 33, hora real da leitura, manhã com 30 ou 31 antes do desembarque. Registro antigo disponível. |
| US3 | Aproximar-se de E15 sem fruta, com fruta e com a isca em cima das pegadas. Ler, fechar, deixar e recolher. | Comando e contorno concordam. A primeira leitura não altera a fruta. Um botão não dispara duas ações. |
| US4 | Chegar à horta antes de Caio, pedir dica na busca, espera e fuga. Repetir após ouvi-lo. Virar o dia com fruta guardada e depois em outra partida com a isca no chão. | Dicas acompanham a ação. Não sobra tarefa de isca no Dia 2. Cisterna e fatos presentes. Conferir ainda captura e oportunidades de abrigo. |
| US5 | Com perda de Marina, bater nos Costa durante uma visita externa de Inês. Seguir a pista, conversar e voltar. Repetir com apresentação no Dia 1. | A visita é possível sem entrar em casa fechada. Nenhuma pergunta direta fica sem resposta. Luto lembrado, visita encerrada após conversar. |
| US6 | Ler aviso ampliado. Combinar discussão vista/pulada com confirmação por Nuno/Luana primeiro. Mostrar de novo e perguntar pelo significado. | Marca visível. Sem autoria presumida. Depoimento com fonte correta, sem duplicatas. As duas ordens permitem avançar. |
| US7 | Pedir a primeira dica depois da discussão vista e pulada. Repetir ao mudar a rotina de Nuno e fora do píer. | É possível encontrá-lo pela descrição e local. Comentário de Artur fica para uma pausa. |
| US8 | Após o resgate, abrir o aviso imediatamente ou seguir os amigos para o Armazém. | Saída e ação legíveis durante o chamado. Chuva recua sem corte para sol ou atraso na missão. |
| US9 | Sem áudio, errar uma vez e acertar duas vezes, com e sem ajuda. | Distinguir espera, erro e acerto. A mão não cobre Artur ao contar. |
| US10 | Rever separadamente a perda de Marina, Raul e Lídia. Pular e reiniciar em uma repetição. | Cadeira isolada antes de cada nome. Móveis e portas restaurados ao sair. |
| US11 | Rever o abraço, a apresentação e a descida do peixe e a transição de perseguição para busca. | Mão visível no casaco, peixe destacado do short e policiais com passos e olhares distintos. Mesma detecção e captura. |

## Encerrar

Na passagem contínua, conferir também o retorno a Nuno, a orientação do mapa e a subida e descida do trio na escada. No teste de estreia, observar sem indicar o caminho ou a solução. Registrar se a pessoa localiza Nuno, lê E15 carregando fruta, identifica a fonte do visto e explica a diferença entre as contagens. Se faltar uma oportunidade, registrar o critério como pendente.

Guardar tomadas da câmera real em `output/Qualidade251/USnn/` pelo número do caso, na resolução do jogo e sem ampliação. Para gestos, incluir sequência ou vídeo. Registrar em [tasks.md](tasks.md) revisão, entrada, estado inicial, resultado, mídia e limites. Comparar o Console com a linha de base. Sair do modo de jogo e restaurar ajustes temporários.

```sh
rtk proxy unity command --caller plugin --skill unity-pipeline editor.playmode stop
rtk proxy unity command --caller plugin --skill unity-pipeline console status
rtk git diff --check
rtk git status -sb
```
