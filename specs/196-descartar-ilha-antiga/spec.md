# Spec 196 — Plano de migração da ilha antiga para a ilha v3

**Branch:** `196-descartar-ilha-antiga` (sobre `195-paleta-casas`, pilha local, sem push nem merge) · **Data:** 12/12/2026 · **Estado:** plano, aguardando avaliação do Bruno
**Pedidos:** Bruno, 11/12: "descarte a ilha antiga para seguirmos só com a nova"; 12/12: "faça então o plano de migração das coisas para a nova ilha até podermos desligar ela".

## Objetivo
Hoje a `Ilha_Principal` tem as duas ilhas. A antiga (`Island023` e 11 raízes soltas perto da origem) concentra tudo o que é vivo: NPCs, rotinas, caminhos, objetos de atividade, diálogo e coletáveis. A v3 (`Ilha v3 — teste`, em x = 400) tem o terreno, as construções e o ambiente, mas nada vivo, e o jogo só chega nela pelo desvio de `IlhaV3Visita`. O plano leva para a v3, em etapas curtas, tudo o que precisa continuar. Ao fim, a ilha antiga é desligada e depois apagada.

Cada etapa abaixo vira uma spec própria (197, 198…), com aprovação antes de implementar, como manda o `AGENTS.md`.

## Mapa do que existe (levantado no Editor em 11 e 12/12)

| Sistema na ilha antiga | Onde está | Destino |
|---|---|---|
| Início do jogo | `CaisSessionController.spawnPoint` → `Island023/Spawn023`; desvio por `IlhaV3Visita` | migrar (E1) |
| Escadas do jogador | `CaisPlayerController.stairRamps` e `StairFootPlacement.stairFlights` → rampas e degraus B3/L3 | migrar (E1) |
| Câmera | `CaisCameraRig.bendView` → enquadramento da curva do cais antigo | migrar (E1) |
| Luzes da grama da v3 | `CoastalGrass.localLights` (grama e capim da v3) → 16 luzes de `Luzes noturnas da vila` | migrar (E1) |
| Fontes do gerador da v3 | `BuildTerrain174` e `.Ambiente175` copiam da antiga o mar, as camadas do terreno, a grama, as luminárias e os anexos das casas | migrar (E2) |
| NavMesh | só cobre a ilha antiga (`IslandWaypointNetwork.navigation`); a v3 não tem NavMesh | refazer (E3) |
| Rede de caminhos | `Waypoints da ilha`: 12 destinos, 17 acessos a portas, 340 pontos de distribuição, 1 área isolada | refazer (E3) |
| Pontos de rotina | 21 pontos (`front_A1…L4`, `front_venda/oficina/salao/igreja/armazem_cais`, `beach_west/center/east`, `well_water`), mais os alvos `square_largo`, `square_venda`, `village_square`, `beach`, `beach_east_path`, `water_source_square` das agendas | migrar (E4) |
| Objetos de atividade | 2 bancos, pesca no píer, poço (`SmartObject`) | migrar (E4) |
| NPCs | `Elenco da ilha 045` (Artur Marçal, Teresa Faria, Amiga de coral, Amigo de verde), `Moradores060` (11 moradores), Bento Nogueira (vendedor) | migrar (E5) |
| Agendas | 15 JSON em `NpcScheduling/Data/npcs/world_integration`, com 393 entradas que só usam ids de ponto | ficam iguais (E5) |
| Diálogo, coletáveis, calendário | `IslandDialogue` → Nuno, Luana, Ivo; `IslandInventory` → 3 coletáveis do cais e da praça; `PlayerInteractionPrompt.calendar` → relógio das rotinas | migrar (E6) |
| Gaivotas | 3 sobrevoos sobre a enseada | migrar (E6) |
| Testes de Play Mode das NPCs | procuram o Ivo e os pontos na `Ilha_Principal` | ajustar (E6) |
| Terreno, casas Tripo, vegetação 032/083, guias 043, meio-fio, ruas, barcos e luzes da raiz | só da antiga; a v3 já tem os seus | descartar (E7) |

**Compartilhado, não muda:** `Coastal Sun` (relógio dia/noite), `PlayerPrototype`, `Cais Gameplay Camera`, `Controls HUD`, `Cais Session` e a v3 inteira. Os prefabs das casas modulares (inclusive o da Marçal Artur), os interiores `*_Tripo_Interior` já postos nos lotes da v3, o kit modular, os materiais da paleta 195 e os modelos de NPCs ficam.

### Lotes antigos e lotes da v3
Esta tabela casa os lotes pelos interiores que a v3 já reaproveita e define para onde vão os pontos `front_*` e as casas das NPCs.

| Antigo | v3 | Antigo | v3 |
|---|---|---|---|
| B1 | Marçal (Artur) | A1 | Neves |
| B2 | Pires | A2 | Faria (Amélia) |
| B3 | Faria (Teresa) | A3 | Batista |
| B4 | Marçal (Raul) | A4 | Seixas |
| L1 | Nogueira | L2 | Costa |
| L3 | Gomes | L4 | Joaquim (ver dúvida 1) |
| Venda | Venda | Oficina | Oficina (Nina) |
| Salão | Salão comunitário e escola | Igreja | Igreja |
| Armazém do cais | Galpão do cais | Poço (`well_water`) | Chafariz do largo (ver dúvida 2) |
| Praça (`square_*`, `village_square`) | Largo | Praias (`beach_*`) | Praia da v3, de oeste a leste |

## Etapas

**E1 — O jogo começa na v3** (sem dependências)
Spawn no `Spawn174`; `IlhaV3Visita` sai; rampas e degraus do jogador vêm das escadarias da v3; enquadramento do cais refeito no cais da v3; grama e capim usam as luzes da própria v3. A ilha antiga continua na cena, intocada.
*Aceite:* Play Mode começa no cais da v3 sem desvio; teste a pé cais → largo → igreja → ruína → mirante; Console sem erros.

**E2 — Gerador da v3 independente** (sem dependências; pode correr junto com a E1)
O que o gerador copia da antiga passa a vir de assets: material do mar, camadas do terreno, preset da grama, prefabs das luminárias e anexos das casas (já nos prefabs das casas ou num preset por casa).
*Aceite:* com `Island023` desligada, o gerador roda sem aviso de "ilha atual ausente" e a v3 sai igual (comparação de duas gerações, que ficou pendente na 174).

**E3 — Navegação na v3** (depois da E1)
NavMesh da v3; rede de caminhos nova com destinos, um acesso por porta de casa, pontos de distribuição gerados do terreno e áreas isoladas (ilhota, mirante). O `IslandWaypointSetup` passa a ler a v3.
*Aceite:* da porta de cada casa até o largo, a praia e o cais existe caminho, sem atravessar muro nem escadaria sem rampa.

**E4 — Pontos de rotina e objetos de atividade** (depois da E3)
Os ids das agendas continuam os mesmos e só mudam de lugar, pela tabela acima. Bancos no largo, pesca no cais da v3 e coleta de água no chafariz.
*Aceite:* todos os 27 ids das agendas resolvem para um ponto da v3 (verificação em lote no Editor); nenhum `SmartObject` fica na antiga.

**E5 — NPCs na v3** (depois da E4)
As 15 NPCs com agenda, mais o Bento na venda, passam para a v3, cada uma com a casa da tabela. As agendas JSON não mudam.
*Aceite:* um dia acelerado inteiro com as 15 rotinas sem NPC presa, caindo ou atravessando parede, e o Ivo coletando água no chafariz.

**E6 — Interação e testes** (depois da E5)
Diálogo com Nuno, Luana e Ivo; os 3 coletáveis no cais e no largo da v3; calendário ligado ao relógio das rotinas da v3; gaivotas sobre a enseada da v3; testes de Play Mode das NPCs passando na v3.
*Aceite:* conversa com os três, coleta dos três itens e testes de Play Mode das NPCs verdes.

**E7 — Desligar e apagar a ilha antiga** (depois de E1 a E6)
Primeiro uma rodada de jogo com todas as raízes antigas desligadas. Depois, com aprovação, elas são apagadas da cena, junto com os assets e scripts exclusivos (`Art/Environment/Islands/Island023*`, `WorldBuilder/Island023`, `Island023.cs`, pilotos que só servem à antiga e o menu "Alternar ilha atual × v3"), cada um conferido contra as outras cenas, os prefabs e os scripts. O inventário de interiores é atualizado.
*Aceite:* a `Ilha_Principal` só tem a v3 e os sistemas compartilhados; Console, Play Mode, teste a pé e testes verdes.

Ordem sugerida: E1 e E2 primeiro (independentes), depois E3 → E4 → E5 → E6 em sequência, e a E7 por último. As E1 e E2 são pequenas. As E3 e E5 são as maiores.

## Dúvidas para o Bruno
1. **L4:** a v3 pôs o interior L4 na casa do Joaquim, mas uma spec anterior chama a L4 de "lote Moura". Para onde vão o ponto `front_L4` e quem morava lá?
2. **Água:** o Ivo coleta água no poço. Na v3 isso fica no chafariz do largo ou na cisterna?
3. **Famílias novas sem NPC:** Gomes, Moura (Cecília), Nogueira, Seixas, Costa e Marçal (Raul e Nina) ainda não têm NPC nem agenda. Isso fica fora desta migração e entra em outra spec?
4. **Protótipos antigos:** as cenas `Ilha_Bruta_003`, `Ilha_Relevo_004/005`, `Cais_*` e `Grama_Piloto_078` também entram na E7?

## Fora de escopo
NPCs e agendas novas para as famílias da v3; mudar a v3 de lugar (continua em x = 400); push e merge na `main`.
