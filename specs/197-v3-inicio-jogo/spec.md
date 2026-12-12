# Spec 197 — O jogo começa na ilha v3 (E1 da migração 196)

**Branch:** `197-v3-inicio-jogo` (sobre `196-descartar-ilha-antiga`, pilha local, sem push nem merge) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno
**Origem:** etapa E1 do plano de migração em `specs/196-descartar-ilha-antiga/spec.md`.

## Objetivo
Hoje o Play Mode começa na ilha antiga, e o objeto `Visita à ilha v3 (teste)` (desligado) leva o jogador à v3 por um desvio (`IlhaV3Visita`). Depois desta entrega, o jogo começa no cais da v3 por padrão, sem desvio, e o jogador, a câmera e a grama da v3 não dependem mais de nada da ilha antiga. A ilha antiga continua na cena, intocada, para as etapas seguintes.

## O que muda
1. **Início:** `CaisSessionController.spawnPoint` passa de `Island023/Spawn023` para `Ilha v3 — teste/Spawn174` (370, 2,1, −42). A área de jogo e a recuperação de queda usam os limites da v3, como `IlhaV3Visita` faz hoje. `IlhaV3Visita` e seu objeto saem da cena, e o menu "Começar o jogo na ilha v3" perde o sentido.
2. **Escadas do jogador:** `CaisPlayerController.stairRamps` (rampas B3 e L3) e `StairFootPlacement.stairFlights` (degraus B3) apontam para a ilha antiga. Passam a apontar para as 11 escadarias da v3 (rampas de colisão e degraus), para os pés do protagonista assentarem nos degraus.
3. **Câmera:** `CaisCameraRig.bendView` aponta para o enquadramento da curva do cais antigo. Na v3 o cais é outro, então o enquadramento é refeito no cais da v3 (ou removido, se a câmera de exploração sozinha der um bom quadro).
4. **Grama:** `CoastalGrass.localLights` da grama e do capim da v3 apontam para 16 luzes de `Luzes noturnas da vila`. Passam a apontar para as luzes de `Luzes da noite (como na ilha atual)`, dentro da própria v3.

## Aceite
1. Play Mode começa no cais da v3, sem `IlhaV3Visita`, com Console sem erros novos.
2. Teste a pé: cais → largo → igreja → ruína → mirante, e cais → praia → largo, sem travar, escorregar nem atravessar o chão, subindo e descendo as escadarias com os pés nos degraus.
3. Quadros com a câmera do jogo no cais e no largo, antes e depois.
4. À noite, a grama da v3 reage às luzes da v3. Com `Island023` e as raízes antigas desligadas na cena, nada muda (verificação por desligar e jogar, sem apagar).
5. Compilação e Console limpos; nenhuma referência da cena ativa (`CaisSessionController`, `CaisPlayerController`, `StairFootPlacement`, `CaisCameraRig`, `CoastalGrass`) aponta para objetos de `Island023` ou das raízes antigas.

## Fora de escopo
Gerador da v3 (E2), NavMesh e caminhos (E3), NPCs e rotinas (E4–E6), apagar a ilha antiga (E7), push e merge na `main`.

## Registro da entrega (12/12)
- **Feito:** `spawnPoint` da sessão agora é o `Spawn174` (movido para o cais de pedra, (−28,5; −44,5), virado para o largo), com a área de recuperação da v3. Rampas e degraus do jogador, `bendView` e `routeViews` da câmera foram esvaziados: a v3 tem degraus só visuais (sem colisores) e esses enquadramentos eram da ilha antiga. `CoastalGrass` da grama e do capim da v3 usa agora as 63 luzes de `Luzes da noite (como na ilha atual)`. `IlhaV3Visita` (que estava **ligado** na cena, ao contrário do que a spec 174 registrava), seu objeto, o script e o menu "Começar o jogo na ilha v3" saíram; o gerador cria o `Spawn174` já na nova pose.
- **Verificado no Editor (projeto principal):** compilação limpa; Play Mode começa com o jogador no cais da v3 em (371,5; 0,93; −44,5), sessão inicializada, 0 recuperações; Console sem erro de código (só 6 avisos repetidos de pacote `org.khronos.unitygltf` sem `.meta`, vindos do `AssetDatabase.Refresh` ao salvar a cena, sem relação com esta entrega). Quadro: `evidencias/vista-jogo-cais-depois.png`.
- **Teste a pé, parcial:** com o `CaisPlayerController` real e input simulado, cais → largo → igreja → trilha da ruína chegam sem travar até ≈ (12,9; 46,0). Dali o jogador para contra um degrau de terreno de ≈ 0,41 m (o `stepOffset` é 0,40) no caminho até o mirante (10,5; 47,5). O terreno e os colisores não foram tocados nesta entrega, então o degrau já existia; a spec 174 registrava o mirante alcançado, de modo que algo no relevo mudou depois (a investigar). O percurso cais → praia → padaria → largo não foi refeito.
- **Não feito:** quadros "antes" e do largo, e o enquadramento próprio do cais da v3 (a câmera de exploração segue o jogador sem `bendView`).
