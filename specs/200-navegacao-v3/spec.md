# Spec 200 — Navegação da ilha v3: NavMesh e rede de caminhos (E3 da migração 196)

**Branch:** `200-navegacao-v3` (sobre `199-gerador-independente`, pilha local) · **Data:** 12/12/2026 · **Estado:** rascunho, aguardando aprovação do Bruno · **Depende de:** 198 (degrau do mirante) e 199 (gerador independente)

## Problema
A v3 não tem NavMesh nem rede de caminhos. `IslandWaypointSetup` (menu Freyja/Navegação/Gerar waypoints da ilha) só sabe ler `Island023`: monta o NavMesh a partir dos colisores dela, marca os prédios como "Not Walkable" e gera a rede `Waypoints da ilha` (12 destinos, 17 acessos a portas, 340 pontos de distribuição, 1 área isolada, 21 pontos de locais). Sem isso as NPCs da v3 não andam.

## Objetivo
`IslandWaypointSetup` passa a gerar a navegação da v3, a partir da v3 e de `layout.json`, e a ilha antiga deixa de ser lida.

## Decisões de projeto
- **Agente:** os mesmos parâmetros de hoje (raio 0,25; altura 1,65; subida 0,4; declive 46°; voxel 0,09; área mínima 1 m²), para as NPCs andarem como já andam.
- **Fontes:** colisores físicos da v3 (terreno, píer, muros, casas, escadas), sem triggers e sem o mar; prédios e galpão como "Not Walkable", como hoje. O terreno vai até y = 0 sob o mar: o NavMesh fica só acima da linha d'água.
- **Asset:** `Assets/_Project/Data/IlhaWaypointNavigation.asset` hoje é da ilha antiga. A v3 ganha um asset novo (`NavegacaoV3.asset`), e o antigo só sai na E7.
- **Rede:** destinos e acessos vêm de `layout.json` (lotes, largo, praia, cais, igreja, horta, ruína, mirante); um acesso por porta de casa, na frente do lote; pontos de distribuição gerados do terreno pela mesma regra de hoje; área isolada para a ilhota e o mirante.
- **Degrau:** o `agentClimb` de 0,4 m é o mesmo limite do degrau de 0,41 m da spec 198, então a 198 vem antes.

## Aceite
1. NavMesh da v3 gerado sem aviso e sem ler `Island023`; rodar duas vezes dá o mesmo asset (mesmas contagens de vértices e triângulos).
2. Da porta de cada casa até o largo, a praia e o cais existe caminho no NavMesh, sem atravessar muro nem prédio, medido por `NavMesh.CalculatePath` em lote (relatório em `evidencias/caminhos.json`).
3. Do cais ao largo o caminho tem até ≈ 35 s a pé (meta da 174: ≈ 1 min).
4. Ilhota e mirante marcados como áreas isoladas, sem caminho até o largo por cima da água.
5. Console limpo; a `Ilha_Principal` só ganha o novo `Waypoints da ilha` da v3 (o antigo continua até a E7).

## Fora de escopo
NPCs, pontos de rotina por id e objetos de atividade (E4 e E5); apagar a ilha antiga (E7).
