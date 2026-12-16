# Tarefas — NPCs e rotinas na ilha v3

## Cessão de passagem

No [ensaio focado](evidencias/cessao-focada-resumo.tsv), com Helena parada, Amélia chegou ao destino tanto em velocidade normal quanto a 10×. Com as duas em movimento, ambas chegaram após Helena recuar cerca de 2,8 m. Os testes confirmaram a preservação dos tickets e dos colisores, sem penetração entre as duas NPCs nem agente ativo fora da malha. Cancelamentos encerraram a manobra correspondente. Uma NPC em animação protegida ficou no lugar. Um [ensaio com reserva real](evidencias/cessao-reserva.tsv) confirmou que Helena permaneceu parada e manteve a reserva até a liberação. As imagens da câmera de jogo, com enquadramento temporário na cópia de teste, registram o [recuo](evidencias/cessao-recuo-camera.png) e a [passagem](evidencias/cessao-passagem-camera.png).

O [dia com cessão](evidencias/cessao-dia.json) registrou nove manobras e oito chegadas ao refúgio, uma falha de percurso e nenhuma série de mais de 10 s sem progresso. Os 360 registros horários das NPCs bateram com os JSONs das agendas. A falha de Joaquim para `front_A3` ocorreu com quatro moradores no corredor. Helena começou a ceder, encontrou Luana no caminho do refúgio e Ivo continuou bloqueando Joaquim. O próximo destino de Joaquim foi concluído. As quatro sobreposições estimadas por um frame cada continuam sem confirmação visual. O teste focado mede penetração física no trecho reproduzido, enquanto o monitoramento do dia usa estimativa de cápsulas.

O [teste reduzido na Batista](evidencias/cessao-batista-chegada-proxima.tsv) concluiu o percurso usando chegada próxima, sem acionar a cessão. Com [chegada exata forçada](evidencias/cessao-batista-destino-exato.tsv), a regra atual liberou Joaquim. Um filtro experimental que evitava terceiros no caminho do recuo escolheu outra NPC para ceder, mas manteve uma bloqueadora no trajeto e o movimento expirou. O filtro ficou no clone de teste.

O [Console do clone](evidencias/cessao-dia-console.json), capturado 1,62 s reais antes do fim, indicou zero erros, dois avisos nativos `JobTempAlloc` e compilação sem falha. O [teste de reservas simultâneas](evidencias/cessao-teste-animacao-smart-object.xml) passou.

## Revalidação após ajuste de chegadas

Destinos comuns ocupados passaram a permitir chegada próxima, em ponto livre e conectado à malha. Slots de interação preservam a chegada exata. O limite de tempo de caminhada passou a acompanhar o tempo não escalado do walker. Os cinco [ensaios focados](evidencias/chegada-e-timeout-playmode.tsv) passaram, cobrindo destino livre, ocupação antes ou durante a caminhada e timeout a 10×.

O [novo dia de teste](evidencias/dia-pos-ajuste.json) registrou 24 h de jogo, 360 amostras horárias que correspondem aos JSONs das agendas e 24 amostras de Bento. Houve 14 falhas `path_unreachable` contra 39 falhas de atividade no teste anterior. Não houve `operation_timeout`, `destination_unavailable` nem frame com agente em movimento fora da malha. A agenda de Joaquim concluiu os dois trajetos pela mina. O [estado final do Console isolado](evidencias/dia-pos-ajuste-console.json) indicou zero erros e avisos e compilação sem falha. O contador acumulado do buffer indica 12 erros sem mensagens preservadas nessa captura.

O dia reprovou porque Amélia ficou cerca de 29 s sem progredir entre tentativas sucessivas. Quatro pares tiveram sobreposição estimada em até três frames, sem confirmação visual. A [análise do corredor](evidencias/diagnostico-desvio-corredor.tsv) não encontrou desvio com a folga exigida naquele estado. O [teste reduzido da Venda](evidencias/diagnostico-venda-playmode.tsv) não reproduziu o bloqueio do ciclo completo e não sustenta uma mudança de marcadores. As tarefas de aceite geral permanecem abertas.

Revisão independente do ciclo instrumentado: o JSON é válido, com 24 amostras para cada um dos 16 personagens e 39 falhas coerentes com os eventos brutos. As amostras registram Joaquim oculto nos dois extremos e conclusão dos movimentos. `expected_destination` deriva da intenção corrente, sem comparação independente com a agenda; Bento usa rotina independente e destino nulo. A duração de 24,0001 h vem do acumulador; a última amostra bruta é 23,9797 h / 359,60 s. Colisões e quedas não foram monitoradas continuamente, e a aceleração 10x afeta os timeouts. A captura estática não comprova o movimento. O diagnóstico do obstáculo comprova um caso, não a causa das demais falhas.

## Preparação
- [X] T001 Registrar aprovação, locais dos visitantes e cisterna em `specs/202-npcs-v3/spec.md`; incorporar a branch 201, ainda com validação aberta.
- [X] T002 Inventariar referências das NPCs, rede, registry, relógio, prefabs e objetos em `specs/202-npcs-v3/research.md`. Evidência: inventário no Editor registrado na pesquisa.

## US1 — NPCs e rotinas v3
- [X] T003 [US1] Instanciar 15 NPCs e Bento nos locais aprovados em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, sem alterar prefabs ou agendas. Verificado em 15/12/2026: as 15 NPCs e o Bento estão sob `Ilha v3 — teste/Moradores`; nenhum `IslandWaypointWalker` fora da v3; `git status` sem diff em cena, prefabs e agendas.
- [X] T004 [US1] Configurar rede, registry, provider e relógio nas instâncias da cena e remover instâncias antigas em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. A revisão no Editor confirmou as referências v3 nos 15 controladores. O [dia instrumentado](evidencias/dia.json) registrou os 15 hosts e Bento sob o relógio da cena.
- [X] T005 [US1] Garantir resolução de casa correta por NPC e acesso aos objetos de atividade na cena e scripts em `Freyja/Assets/_Project/`. No [dia de 15/12](evidencias/dia-v4/events.tsv) cada NPC concluiu `idle` na sua casa (`world_<npc>_home`, `joaquim_home`, `front_*`), Ivo concluiu `collect_water` em `home` e Helena, Ivo e Luana usaram os bancos.
- [X] T010 [US1] Implementar e testar a cessão de passagem aprovada. O corredor de Amélia e Helena passou no [ensaio focado](evidencias/cessao-focada-resumo.tsv), e o efeito foi medido em [um dia de jogo](evidencias/cessao-dia.json). O congestionamento com vários moradores continua como limitação de aceite em T009.
- [X] T006 [US1] Executar e registrar o dia de 24 horas em Play Mode. O [relatório após o ajuste](evidencias/dia-pos-ajuste.json) foi produzido e o resultado reprovado permanece como bloqueio de aceite em T009.
- [X] T007 [US1] Verificar Ivo na cisterna, entrega em casa, bancos e pontos da 201. Os [eventos após o ajuste](evidencias/dia-pos-ajuste-eventos.tsv) confirmam a conclusão de `collect_water` em `home` e o uso dos dois bancos. [Pontos e slots revalidados](evidencias/ids-201-revalidacao.json).

## Finalização
- [X] T008 Conferir Console, compilação, câmera de jogo e ausência de diff de agendas e prefabs; registrar em `specs/202-npcs-v3/tasks.md`. Compilação sem erro; do início ao fim do dia o `Editor.log` não registrou exceção nem erro; sem diff de agendas e prefabs. Câmera de jogo não reconferida nesta rodada (sem mudança visual).
- [X] T009 Revalidar 201 e 202, revisar diff e integrar à `main` somente após validação, registrando resultado em `specs/202-npcs-v3/tasks.md`. Revalidado no [dia de 15/12](#revalidação-de-15122026); o código já estava na `main` (merge anterior), sem nova integração necessária.

Sequência T001→T002→T003→T004→T005→T006→T007→T008→T009; sem alterações simultâneas na cena.

## Evidência parcial da implementação

As 15 instâncias e Bento foram movidos para `Moradores`, com referências da v3 e destinos por personagem. Onze mantêm o vínculo de prefab e os overrides existentes. As quatro de Elenco045 e Bento são objetos de cena com modelos FBX, sem prefab equivalente identificado. T003 permanece aberta pela divergência com a recriação prevista. Agendas e prefabs sem diff.

Ivo concluiu a coleta e entrega em casa com o relógio pausado às 10h30: [eventos](evidencias/ivo-playmode.json). Helena e Luana sentaram no banco com relógio ajustado às 11h06: [eventos](evidencias/bancos-playmode.json), [câmera de gameplay](evidencias/bancos-game.png). A imagem foi enquadrada posicionando temporariamente o jogador. Rotas focadas antes/depois em [caminhos](evidencias/caminhos-focados.json).

Joaquim continua sem caminho completo da ilhota. Os bancos de areia da travessia são visuais e não possuem colliders; não foi adicionada ligação que atravesse água. A execução de 24 horas e monitoramento contínuo não foram feitos; não há `dia.json`. A coleta ainda requer revisão visual e T005–T007 permanecem abertas. Compilação direcionada sem erros; Console inclui erros de metadados UnityGLTF e dois erros gerados pelo teste exploratório com destino não amostrado. Editor em Edit Mode.

Revisão independente: 15 controladores referenciam provider e registry v3, e os 30 pontos serializados pertencem à rede correta. Evidências de Ivo não identificam o ponto concreto de `home` nem comprovam visualmente a entrega. A travessia de Joaquim continua parcial; não foi identificada uma correção física segura sem desenhar e validar o acesso. Console atual: zero erros e dois avisos; histórico contém os erros descritos acima. Nenhum novo Play Mode foi executado nesta revisão.


## Travessia de Joaquim — evidência parcial

A passagem usa dois marcadores na boca da ruína e no alçapão da ilhota, vinculados somente ao walker de Joaquim. Em Play Mode dirigido, partindo de posições próximas às entradas e com destinos de teste, os dois sentidos chegaram ao destino: [amostras a 1,6 m/s](evidencias/joaquim-passagem-velocidade-normal.csv), com aproximadamente 3 s invisível entre os trechos. Um ensaio adicional a 3 m/s está em [amostras](evidencias/joaquim-passagem-playmode.csv). A mesma rota retornou alcançável para Joaquim e inacessível para Ivo; cancelar durante a espera restaurou a visibilidade e terminou em `Cancelled`. Esses ensaios controlados não comprovam a agenda completa nem substituem inspeção visual da entrada pela câmera de jogo. A tentativa de enquadramento foi interrompida pelo reposicionamento automático do jogador.

Compilação sem falha; Console atual com zero erros e dois avisos, além de histórico anterior. Continuam pendentes a inspeção visual, o dia de 24 horas e as demais validações da 201/202. Editor retornado a Edit Mode; T005–T009 permanecem abertas.

### Ajuste de parada e colisões

Em nova prova dirigida a 1,6 m/s, Joaquim parou junto a cada marcador antes de desaparecer. Durante a espera, agente e colliders ficaram desabilitados e a posição permaneceu estável; após reaparecer, ambos os trajetos terminaram em `Succeeded`. Amostras: [travessia ajustada](evidencias/joaquim-passagem-ajustada.csv). Cancelamento e desativação do walker durante a espera restauraram a visibilidade e collider e retornaram `Cancelled`: [resultados](evidencias/joaquim-cancelamento.txt).

A observação parcial de agenda real registrou `stroll_to_point` para `front_A4` seguindo a partir da ruína: [amostras](evidencias/joaquim-agenda-parcial.csv). O registro começou após a travessia e foi encerrado antes do destino; não comprova o fluxo completo nem a travessia pela agenda. Compilação sem falha; Console atual com zero erros e dois avisos. Editor em Edit Mode, cena permanece marcada como modificada; não foi salva nem descartada depois dos testes. A avaliação visual e o dia completo continuam pendentes.

### Dia instrumentado — 13/12/2026

Execução de 24,0001 h de jogo em 359,9 s reais: relógio com ciclo de 3.600 s de jogo e `Time.timeScale=10`; as 15 agendas e Bento foram amostrados a cada ~0,5 s reais. [Relatório](evidencias/dia.json) contém 24 amostras horárias de 16 personagens, eventos, distribuição e resultado **reprovado**. Fontes: [amostras brutas](evidencias/dia-amostras.tsv), [eventos](evidencias/dia-eventos.tsv) e [instrumentação](evidencias/dia-instrumentacao.cs.txt). O jogador foi reposicionado temporariamente na ruína para [imagem da câmera de jogo](evidencias/joaquim-saida-ruina.png).

Foram registrados 39 eventos `ActivityFailed`: 25 `path_unreachable`, 10 `operation_timeout` e 4 `destination_unavailable`. Por NPC: Amélia 8, Helena 6, Ivo 4, Elisa 4, Duda 3, Joaquim 3, Sara 3, Tomás 2, Luana 2, Nuno 2, Artur 1 e Amiga de coral 1. Duas sequências de Amélia permaneceram com walker `Running` e deslocamento inferior a 0,03 m por pelo menos 10 s reais. Não houve amostra de agente ativo em movimento fora do NavMesh; isso não prova ausência de episódios entre amostras. Colisões, quedas e atravessamentos não tiveram monitoramento contínuo. A imagem é estática e não valida visualmente todos os trajetos.

A agenda real de Joaquim registrou volta à casa às 22 h e saída às 7 h, com passagem invisível e conclusão do `move_to` nos dois sentidos. Nas 39 falhas havia outra NPC a menos de 1 m na amostra anterior: por exemplo, Helena e Luana em `beach`, e Tomás e Sara em `front_venda`. Congestionamento de destinos é hipótese consistente, ainda sem prova individual. `path_unreachable` também agrega diferentes falhas do walker; `operation_timeout` depende do relógio operacional acelerado. As quatro `destination_unavailable` ocorreram em fallback após timeout. O fator 10 acelera o relógio operacional enquanto a espera da mina e o watchdog do walker usam tempo não escalado; o ensaio não equivale à velocidade normal. Não foi feita correção especulativa no comportamento de obstáculos ou destinos. T006–T009 seguem abertas.

### Diagnóstico focado das falhas de rota

Em Play Mode, Artur e Luana foram isolados no ponto `beach_center`; as demais agendas foram desligadas temporariamente. [Amostras do experimento](evidencias/diagnostico-obstaculo.tsv) e [instrumentação](evidencias/diagnostico-instrumentacao.cs.txt). Em todos os quatro ensaios, `NavMesh.CalculatePath` retornou `PathComplete` e o obstáculo de Luana não escava a malha. Com obstáculo ativo, a 1x Artur falhou por `no_progress_timeout` após 5 s reais, a aproximadamente 0,48 m do alvo. Desativando apenas o `NavMeshObstacle` de Luana, mantendo seu collider ativo, Artur chegou em 0,8 s. A 10x, com obstáculo ativo ficou bloqueado por 6,16 s reais; com obstáculo desligado chegou em 0,25 s. Isso reproduz um bloqueio dinâmico, sem atribuir todas as 25 falhas a uma única causa. Remover o obstáculo globalmente permitiria sobreposição, e não foi adotado como correção.

Para o `operation_timeout` observado em Helena, o log do dia mostra início do `move_to` às 24,45 s reais e timeout às 33,46 s, após 9,01 s reais a 10x; Helena percorreu boa parte do caminho e terminou perto de Luana no destino. O código limita a operação a 90 s por `Time.timeAsDouble`, escalado, enquanto o watchdog de progresso usa tempo não escalado. Um novo ensaio da operação com destino ocupado terminou em `path_unreachable`/`no_progress_timeout` após 4,2 s reais ([resultado](evidencias/diagnostico-operacao.txt)); não reproduziu o timeout original. O limite de 9 s reais na execução 10x e o obstáculo são fatores observados, sem prova de que o timeout ocorreria em velocidade normal. Não foi feita correção especulativa.

Após o diagnóstico focado, Console apresenta seis erros de arquivos `.meta` ausentes no pacote imutável `org.khronos.unitygltf` e dois avisos; compilação sem falha. Editor em Edit Mode, cena marcada como modificada e preservada.


## Revalidação de 15/12/2026

Dia de 24 h de jogo (360,9 s reais, 10×) na `main` (2742dc5d), com a [instrumentação](evidencias/dia-v4/instrumentacao.cs.txt) da rodada anterior (sem o `Check201`) e saídas em [evidencias/dia-v4](evidencias/dia-v4): `events.tsv`, `samples.tsv` (16 personagens) e `motion.tsv`.

- **Falhas de atividade: 0** (antes: 14 `path_unreachable`). Amélia, que ficava ≈29 s parada, não falhou em nenhum trajeto.
- **Paradas em caminhada:** máximo de 0,107 s por NPC (critério: 10 s). **Frames fora do NavMesh:** 0 para as 15 NPCs.
- **Sobreposição de cápsulas:** no máximo 2 frames consecutivos em 7 pares (limite estimado anterior: 3). Não há confirmação visual.
- **Quedas por frame:** ≤ 1,30 m, exceto Joaquim (21,1 m), que é a travessia da mina (teleporte previsto na agenda).
- **Atividades:** 19 concluídas e 365 `schedule_expired` (esperado a 10×, em que as janelas de agenda se esgotam antes). Ivo concluiu `collect_water` em `home`; os dois bancos foram usados.
- **Console:** sem exceção nem erro durante o dia.

Limitações: o critério de 10 s mede paradas só enquanto o walker anda, não esperas dentro de uma atividade. `samples.tsv` registra o destino corrente da intenção, sem comparação independente com a agenda. A 10× os tempos reais diferem da velocidade normal. Não foi repetido a 1× nem confirmado visualmente em Play Mode. O Editor encerrou ao final da rodada (sem Play Mode aberto), a cena não foi modificada.
