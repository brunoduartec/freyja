# Spec 199 — Gerador da ilha v3 independente da ilha antiga (E2 da migração 196)

**Branch:** `199-gerador-independente` (sobre `198-degrau-mirante`, pilha local, sem push nem merge) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno
**Origem:** etapa E2 do plano em `specs/196-descartar-ilha-antiga/spec.md`.

## Problema
O gerador da v3 (`BuildTerrain174.cs` e as partes `.Ambiente175`, `.CasaGomes176`) só funciona com a ilha antiga na cena. Ele lê, em tempo de geração, objetos de `Island023` e das raízes antigas. Se elas forem apagadas (E7), a v3 não pode mais ser gerada de novo nem corrigida pelo `layout.json`.

## O que o gerador copia hoje da ilha antiga
| Uso | Origem na cena antiga | Destino proposto |
|---|---|---|
| Camadas do chão (`Grass`, `BeachSand`) e `materialTemplate` do terreno | `Terrain` de `Island023` | os mesmos `TerrainLayer` e material, como referências a assets (caminhos fixos no gerador) |
| Mar: camada e sombras do plano | `Island023/Mar` | constantes no gerador (o material já vem de asset: `IslandWaterMain`) |
| Barcos (bote e barco do pescador) | raízes `Bote dos visitantes` e `Barco do pescador` | dois prefabs em `Assets/_Project/Prefabs/`, posição relativa ao píer em `layout.json` |
| Grama e capim | `CoastalGrass` de `Island023` (configurações copiadas) | um preset da grama, em asset, aplicado nos dois `CoastalGrass` da v3 |
| Luzes da noite: luminárias das casas, lampião do cais, lampiões das ruas e do largo, janelas dos Gomes | raiz `Luzes noturnas da vila` e as instâncias antigas dos prefabs das casas (pelas posições relativas) | prefabs de luminária (casa, lampião do percurso 1 e 2, cais) e, por casa, a pose relativa à casa em `layout.json` |
| `VillageNightLights`: modelos das fontes de luz | `VillageNightLights` da raiz antiga | preset em asset com os parâmetros de cada tipo de luz |
| Anexos da casa dos Gomes (fachada e escada, rampa, colisões da varanda, apoio dos degraus, e os ajustes de paredes) | `Island023/.../L3` | prefab `Anexos_Gomes_L3`, lido pela entrada `anexos` do `layout.json` |

## Passos
1. Extrair cada item da tabela para assets (prefabs, presets e referências) a partir da ilha antiga que ainda existe, sem mudar seus valores.
2. Trocar no gerador toda leitura de `Island023` e das raízes antigas por esses assets e por `layout.json`. Nada de `GameObject.Find("Island023…")`, `Island()` nem `SceneRoot` para objetos antigos.
3. Gerar a v3 de novo e comparar com a atual: contagens por grupo (lotes, muros, escadarias, matas, arbustos, flores, luzes), posições e materiais. O resultado deve ser igual, exceto pelo `Spawn174` da spec 197.
4. Gerar duas vezes seguidas e comparar (CS-004 da spec 174, que ficou pendente): o resultado precisa ser o mesmo.

## Aceite
1. Numa cópia da cena sem as raízes antigas (apagadas só nessa cópia), o gerador roda sem aviso de "ilha atual ausente" e a v3 sai igual à atual.
2. Duas gerações seguidas dão o mesmo relatório (`relatorio-gerador.json`) e as mesmas contagens.
3. `grep` por `Island023` e pelos nomes das raízes antigas em `Editor/Terrain174/` não encontra nenhuma leitura de objeto de cena.
4. Compilação e Console limpos; a `Ilha_Principal` real não muda.

## Fora de escopo
Apagar a ilha antiga (E7); NavMesh, NPCs e rotinas (E3 a E6); mudar o visual da v3; push e merge na `main`. Os pilotos antigos (`CaisModularPilot`, `ArmazemModularPilot`, `CasaMarcalPilot`, `CoastalGrassAuthoring`, `IslandWaypointSetup`) que leem a ilha antiga ficam para a E7 e não rodam mais depois dela.
