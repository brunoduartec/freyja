# Spec 202 — NPCs e rotinas na ilha v3 (E5 da migração 196)

**Branch:** `202-npcs-v3` · **Data:** 12/12/2026 · **Estado:** aprovada em 13/12/2026; revalidada em 15/12/2026 · **Depende de:** trabalho da 201, ainda não validado integralmente

## Problema
Todo o elenco vive na ilha antiga: `Elenco da ilha 045` (Artur Marçal, Teresa Faria, Amiga de coral, Amigo de verde) e `Moradores060` (Duda, Elisa, Joaquim e Mauro Neves; Amélia, Sara e Tomás Faria; Helena, Ivo e Luana Batista; Nuno Pires), mais o vendedor Bento Nogueira (`ShopkeeperRoutine`, fora do sistema de agendas). Cada NPC tem `NavMeshAgent`, `IslandWaypointWalker`, `NpcAnimationDriver`, `NpcUnityActivityPorts`, `NpcActivityController` e `NavMeshObstacle`. As 15 agendas JSON existem, mas só rodam na antiga.

## Objetivo
As 15 NPCs com agenda e o Bento passam a existir só na v3, andando pelas suas agendas, sem mudar nenhum JSON de agenda.

## Casa de cada NPC (lote da v3, pelo mapa da spec 201)
| NPC | Lote da v3 |
|---|---|
| Artur Marçal | Marçal (Artur) |
| Teresa Faria | Faria (Teresa) |
| Amélia, Sara e Tomás Faria | Faria (Amélia) |
| Duda, Elisa e Mauro Neves | Neves |
| Joaquim Neves | Joaquim (casa da ilhota) |
| Helena, Ivo e Luana Batista | Batista |
| Nuno Pires | Pires |
| Bento Nogueira | Venda (dentro do balcão) |
| Amiga de coral e Amigo de verde | Largo e praia, respectivamente, como visitantes sem casa nas agendas |

## Passos
1. Instanciar os prefabs dos moradores (`Prefabs/Moradores060`, e os de Elenco 045) em `Ilha v3 — teste/Moradores`, em vez de copiar da antiga. Cada um nasce no seu ponto `home` (porta do lote), com `NavMeshAgent` ligado ao NavMesh da v3.
2. Ligar `NpcWorldRuntimeDriver` ao registro e à rede de caminhos da v3, mais o relógio `CoastalDayNight`.
3. Bento: levar `ShopkeeperRoutine` e o prefab para a venda da v3.
4. Conferir `Studio/Actions` e as `SmartObject` das agendas (coletar água, sentar, passear) contra os objetos da spec 201.
5. Rodar um dia acelerado inteiro e medir.

## Aceite
1. 15 NPCs e o Bento na v3, 0 na ilha antiga; as agendas sem diff.
2. Dia acelerado inteiro (24 h de jogo) em Play Mode: nenhuma NPC presa por mais de 10 s, caindo, atravessando parede ou fora do NavMesh; relatório `evidencias/dia.json` com a posição de cada NPC de hora em hora e o ponto esperado da agenda.
3. O Ivo coleta água na cisterna e leva para casa; as NPCs sentam nos bancos do largo.
4. Console limpo; o prefab de cada NPC não mudou.

## Fora de escopo
Diálogos, coletáveis e calendário (E6); NPCs novas para as famílias sem agenda; apagar a antiga (E7).

## Dependência atual
A implementação da 201 coloca os pontos e objetos na v3, mas as NPCs ainda estão na ilha antiga e não alcançam os quatro objetos de atividade: os 60 caminhos testados foram parciais. A migração precisa validar novamente as duas entregas antes da integração à main. O ponto de água na cisterna foi confirmado por Bruno em 13/12/2026. A região `home` ainda não seleciona uma casa por NPC e deve ser corrigida ou ter o comportamento comprovado para o aceite de entrega de água.

## Travessia de Joaquim — decisão posterior do Bruno
Joaquim entra na entrada da velha mina, desaparece por alguns segundos e reaparece na saída superior, junto à ilhota onde mora. Para cumprir sua rotina nos dois sentidos, usar a passagem também no retorno. Os extremos devem corresponder à ruína da mina e à saída da ilhota da spec 183; não criar travessia sobre a água. Validar entrada, espera, reaparecimento e retomada do destino em ambos os sentidos.

## Cessão de passagem — decisão aprovada pelo Bruno

Se duas NPCs bloquearem a passagem em um corredor, uma delas recua até um trecho mais largo e espera a outra passar. Depois, ambas retomam seus deslocamentos. A regra deve funcionar com um bloqueador parado, sem sobrepor personagens nem atravessar paredes. Validar o caso observado entre Amélia e Helena e repetir o teste de um dia de jogo.
