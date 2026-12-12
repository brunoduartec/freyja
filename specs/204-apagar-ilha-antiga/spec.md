# Spec 204 — Desligar e apagar a ilha antiga (E7 da migração 196)

**Branch:** `204-apagar-ilha-antiga` (sobre `203-interacao-v3`, pilha local) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno · **Depende de:** 197, 199, 200, 201, 202 e 203 (todas integradas)

## Objetivo
Depois de tudo migrado, desligar a ilha antiga, jogar uma rodada inteira e, se nada quebrar, apagá-la da cena e do projeto, deixando só o que a v3 e os sistemas compartilhados usam. O pedido original do Bruno (11/12): "descarte a ilha antiga para seguirmos só com a nova".

## Fase 1 — Desligar (reversível)
Desligar na `Ilha_Principal` as raízes antigas: `Island023`, `Luzes noturnas da vila`, `Vegetação 032`, `Bote dos visitantes`, `Barco do pescador`, `Gaivotas da enseada`, `Inventário 065 — coletáveis`, `Waypoints da ilha`, os dois `NPC Integration Bench`, `Smart Object - Pier Fishing` e `StoneWell_CollectWater` (as que ainda existirem depois da E4 a E6). Jogar a rodada completa: caminhar pelos dois percursos, conversar, coletar, dia acelerado inteiro e noite. Se algo depender delas, aparece aqui, ainda reversível.

## Fase 2 — Apagar da cena
Apagar as raízes antigas da cena e salvar. Console e Play Mode sem erro; `PlayerPrototype`, `Cais Gameplay Camera`, `Controls HUD`, `Cais Session`, `Coastal Sun` e a v3 intactos.

## Fase 3 — Apagar do projeto (só o exclusivo)
Para cada candidato, provar que nenhuma cena, prefab, material, script ou asset da v3 o usa, com `AssetDatabase.GetDependencies` e `grep` de GUID, antes de apagar. Candidatos (a lista final sai da medição, pois muda depois da E5 e da E6):
- Assets só da antiga: `Art/Environment/Islands/Island023` e `Island023Tripo`, `WorldBuilder/Island023`, `Art/Environment/CasaTripoB1146` e `Prefabs/CasaTripoB1146` (se não usados pelos interiores `*_Tripo_Interior` da v3), `Art/Environment/Architecture/Praca027` e `MeioFio042` se sobrarem sem uso, `Art/Environment/Terrain/{IlhaCompacta030,Percursos040,Relevo037}`, vegetação 032 e 083 só da antiga, e `Data/IlhaWaypointNavigation.asset`.
- Scripts e menus que só leem a antiga: `WorldBuilder/Editor/Island023.cs`, `IslandWaypointSetup` (versão antiga), pilotos `CaisModularPilot`, `ArmazemModularPilot`, `CasaMarcalPilot`, `CoastalGrassAuthoring` e `IslandDialogueSetup` que dependam de `Island023`, e o menu "Alternar ilha atual × v3".
- **Não apagar:** os prefabs das casas modulares e o kit modular, os interiores já usados na v3, materiais da paleta 195, modelos e prefabs de NPCs (`Moradores060`, `Elenco045`), agendas e dados de `NpcScheduling`, shaders do mar, `Studio/` e as ferramentas de prova que usam os prefabs dos moradores.

## Fase 4 — Documentação e referências
Atualizar `docs/ai/project-context.md` e `AGENTS.md` (a cena é só a v3, sem `Island023`), o inventário de interiores (`specs/184-inventario-interiores`) e registrar nesta spec o que foi removido, com tamanhos.

## Decisão aberta (Bruno)
Cenas-protótipo `Ilha_Bruta_003`, `Ilha_Relevo_004/005`, `Cais_Caminhada`, `Cais_Iteracao02` e `Grama_Piloto_078`, e `Grama_Piloto_078`: ficam fora desta spec, a menos que o Bruno peça para incluí-las. `NpcAnimation_Demo`, `SmartObjects_Demo` e `WaterShowcase` ficam (os testes de NPCs podem depender delas).

## Aceite
1. Fase 1: rodada completa com tudo desligado, sem erro novo no Console.
2. Fases 2 e 3: a `Ilha_Principal` só tem a v3 e os sistemas compartilhados; nenhum asset da lista "não apagar" foi removido; compilação limpa; os testes de Play Mode e EditMode passam.
3. Gerar a v3 de novo (spec 199) funciona depois da remoção.
4. O Git permite voltar atrás: a remoção fica num commit próprio, sem push nem merge sem o Bruno.

## Fora de escopo
Push e merge na `main` sem pedido; apagar as cenas-protótipo sem decisão do Bruno.
