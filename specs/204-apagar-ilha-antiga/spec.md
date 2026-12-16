# Spec 204 — Desligar e apagar a ilha antiga (E7 da migração 196)

**Branch:** `204-apagar-ilha-antiga` (sobre `203-interacao-v3`, pilha local) · **Data:** 12/12/2026 · **Estado:** revisada em 15/12/2026 com medição preliminar, aguardando aprovação do Bruno · **Depende de:** 197, 199, 200, 201, 202 e 203 (todas na `main`; 199 e 200 com aceites abertos, ver abaixo)

## Situação em 15/12/2026 (medição preliminar, só leitura)
**Cena real (`Ilha_Principal` na `main`):** as raízes antigas ainda estão **ligadas**. A Fase 1 nunca foi feita na cena do repositório; a evidência anterior veio de uma cópia isolada.

**1. A lista de raízes a desligar estava errada.** Seis das raízes citadas já foram migradas e estão em coordenadas da v3 (x ≈ 400), e a 203 e a 202 dependem delas: `Inventário 065 — coletáveis`, `Gaivotas da enseada`, `NPC Integration Bench — West` e `— East`, `Smart Object - Pier Fishing` e `StoneWell_CollectWater`. **Não** entram no desligamento. As raízes realmente antigas são: `Island023`, `Luzes noturnas da vila`, `Vegetação 032`, `Bote dos visitantes`, `Barco do pescador` e `Waypoints da ilha` (a raiz da cena, e não o `Waypoints da ilha` que fica dentro da v3).

**2. Vários "exclusivos da antiga" são usados pela v3** (por GUID, em `Assets/`):

| Candidato | Tamanho | Referenciado de fora por | Veredito |
|---|---|---|---|
| `Art/Environment/Islands/Island023Tripo` | 22 MB | kit de casas (`CasasTripo147/Kit/Piso`, `Parede_Interna`, `Forro`), `Anexos_Gomes_L3`, `SmartObjects_Demo` | **Não apagar** (a v3 usa) |
| `Art/Environment/Islands/Island023` | 624 KB | materiais de `CasaModular145` (Wood, Trim, Dark, Plaster, Roof…) | **Não apagar** (a paleta compartilha) |
| `Art/Environment/Terrain/Relevo037` | 19 MB | `Preset_Grama_199` (preset da grama da v3), `SmartObjects_Demo` | **Não apagar** (a grama da v3 usa) |
| `Art/Environment/CasaTripoB1146` | 1,2 MB | 6 prefabs de `Prefabs/CasaTripoB1146` | Só sai junto com `Prefabs/CasaTripoB1146`, e a cena principal referencia esse prefab: precisa medir se é a antiga ou a v3 |
| `Prefabs/CasaTripoB1146` | 108 KB | `Ilha_Principal` | Idem |
| `WorldBuilder/Island023` | 2,5 MB | `Ilha_Principal` e `SmartObjects_Demo` | Provável exclusivo; depende da cena de demo |
| `Art/Environment/Architecture/Praca027` | 3,2 MB | `Ilha_Principal` e `SmartObjects_Demo` | Provável exclusivo; idem |
| `Art/Environment/Architecture/MeioFio042` | 56 KB | idem | idem |
| `Art/Environment/Terrain/Percursos040` | 3,2 MB | idem | idem |
| `Art/Environment/Terrain/IlhaCompacta030` | 6,5 MB | nenhum | **Exclusivo** |
| `Data/IlhaWaypointNavigation.asset` | 344 KB | `SmartObjects_Demo` | Provável exclusivo; depende da demo |

Scripts que citam `Island023`: `WorldBuilder/Editor/Island023.cs`, `CaisModularPilot`, `CasaMarcalPilot`, `ArmazemModularPilot`, `CoastalGrassAuthoring`.

**3. `SmartObjects_Demo.unity` carrega uma cópia da ilha antiga** (Island023, Praça, meio-fio, percursos, relevo e a rede de caminhos). Apagar esses assets quebra a demo, e os testes de NPCs podem depender dela.

**4. A 199 ainda tem aceites abertos** (luminárias, comparação em cópia sem raízes antigas, determinismo; na cópia sem as raízes faltam referências de luz e dos 15 hosts). O aceite 3 desta spec ("gerar a v3 de novo") depende disso.

## Decisões que preciso do Bruno
1. **`SmartObjects_Demo`:** manter a demo funcionando (então os assets que ela usa ficam) ou migrá-la para a v3/removê-la? Recomendo **manter a demo e os assets que ela usa**: a remoção se limita à cena principal e ao que ninguém mais referencia. A economia cai de ≈60 MB para o que ficar provado exclusivo, mas nada quebra.
2. **Ordem com a 199:** fechar antes os aceites da 199 (luminárias, geração em cópia sem raízes antigas, determinismo), ou apagar assets sem poder provar a regeneração? Recomendo **fechar a 199 antes da Fase 3**. As Fases 1 e 2 (cena) podem andar já.
3. **Cenas-protótipo** (`Ilha_Bruta_003`, `Ilha_Relevo_004/005`, `Cais_Caminhada`, `Cais_Iteracao02`, `Grama_Piloto_078`): recomendo **ficarem fora**, como já estava na spec.

## Objetivo
Depois de tudo migrado, desligar a ilha antiga, jogar uma rodada inteira e, se nada quebrar, apagá-la da cena e do projeto, deixando só o que a v3 e os sistemas compartilhados usam. O pedido original do Bruno (11/12): "descarte a ilha antiga para seguirmos só com a nova".

## Fase 1 — Desligar (reversível)
Desligar na `Ilha_Principal` só as raízes realmente antigas: `Island023`, `Luzes noturnas da vila`, `Vegetação 032`, `Bote dos visitantes`, `Barco do pescador` e o `Waypoints da ilha` da raiz da cena. As raízes já migradas (coletáveis, gaivotas, bancos, pesca no píer e poço) **ficam**. Jogar a rodada completa: caminhar pelos dois percursos, conversar, coletar, dia acelerado inteiro e noite. Se algo depender delas, aparece aqui, ainda reversível.

## Fase 2 — Apagar da cena
Apagar as raízes antigas da cena e salvar. Console e Play Mode sem erro; `PlayerPrototype`, `Cais Gameplay Camera`, `Controls HUD`, `Cais Session`, `Coastal Sun` e a v3 intactos.

## Fase 3 — Apagar do projeto (só o exclusivo)
Para cada candidato, provar que nenhuma cena, prefab, material, script ou asset da v3 o usa, com `AssetDatabase.GetDependencies` e `grep` de GUID, antes de apagar. Candidatos (a lista final sai da medição; ver a tabela da situação de 15/12, em que só `IlhaCompacta030` é comprovadamente exclusivo e vários itens da lista original são compartilhados):
- Assets só da antiga: `Art/Environment/Islands/Island023` e `Island023Tripo`, `WorldBuilder/Island023`, `Art/Environment/CasaTripoB1146` e `Prefabs/CasaTripoB1146` (se não usados pelos interiores `*_Tripo_Interior` da v3), `Art/Environment/Architecture/Praca027` e `MeioFio042` se sobrarem sem uso, `Art/Environment/Terrain/{IlhaCompacta030,Percursos040,Relevo037}`, vegetação 032 e 083 só da antiga, e `Data/IlhaWaypointNavigation.asset`.
- Scripts e menus que só leem a antiga: `WorldBuilder/Editor/Island023.cs`, `IslandWaypointSetup` (versão antiga), pilotos `CaisModularPilot`, `ArmazemModularPilot`, `CasaMarcalPilot`, `CoastalGrassAuthoring` e `IslandDialogueSetup` que dependam de `Island023`, e o menu "Alternar ilha atual × v3".
- **Não apagar:** os prefabs das casas modulares e o kit modular, os interiores já usados na v3, materiais da paleta 195, modelos e prefabs de NPCs (`Moradores060`, `Elenco045`), agendas e dados de `NpcScheduling`, shaders do mar, `Studio/` e as ferramentas de prova que usam os prefabs dos moradores.

## Fase 4 — Documentação e referências
Atualizar `docs/ai/project-context.md` e `AGENTS.md` (a cena é só a v3, sem `Island023`), o inventário de interiores (`specs/184-inventario-interiores`) e registrar nesta spec o que foi removido, com tamanhos.

## Decisão aberta (Bruno)
Cenas-protótipo `Ilha_Bruta_003`, `Ilha_Relevo_004/005`, `Cais_Caminhada`, `Cais_Iteracao02` e `Grama_Piloto_078`: ficam fora desta spec, a menos que o Bruno peça para incluí-las. `NpcAnimation_Demo`, `SmartObjects_Demo` e `WaterShowcase` ficam (os testes de NPCs podem depender delas).

## Aceite
1. Fase 1: rodada completa com tudo desligado, sem erro novo no Console.
2. Fases 2 e 3: a `Ilha_Principal` só tem a v3 e os sistemas compartilhados; nenhum asset da lista "não apagar" foi removido; compilação limpa; os testes de Play Mode e EditMode passam.
3. Gerar a v3 de novo (spec 199) funciona depois da remoção.
4. O Git permite voltar atrás: a remoção fica num commit próprio, sem push nem merge sem o Bruno.

## Fora de escopo
Push e merge na `main` sem pedido; apagar as cenas-protótipo sem decisão do Bruno.
