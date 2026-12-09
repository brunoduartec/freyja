# Tarefas — spec 175

- [x] T1 `layout.json`: `construcao` em 13 lotes; Galpão 10,2 × 8,7, Raul 7,9, Artur 7,4 × 9,1, Gomes 7,6 × 8, Teresa 6,8 (cota 9,75, na altura da rua), Amélia 7,1 × 7,1.
- [x] T2 Gerador: `PlaceBuilding` (giro 180°, centralização, `y` de rebaixo), lote com construção plano até a borda, `altura` e `apoio` opcionais, relatório `construcoes`.
- [x] T3 13/13 cabem no patamar (`relatorio-gerador.json`); desvio de planicidade ≤ 0,10 m nos lotes com construção; menor folga caminho ↔ construção 0,57 m (cais_largo ↔ armazém; a borda do lote está a 0,35 m).
- [x] T4 Play Mode (controle e câmera do jogo, passos de 1/60 s): 13/13 entram, ficam sob o teto e saem (`evidencias/rodada2-medicoes.md`).
- [x] T5 87 árvores MegaKit (proporção da ilha atual) e 77 arbustos `Bush_Common`.
- [x] T6 278 `CoastalFlowers` em volta das casas e do largo (pétalas coral, creme, amarela).
- [x] T7 "Grama v3": `CoastalGrass` copiado da ilha atual, layout próprio `GramaV3Layout.asset` (29,7 mil tufos, 146 células); em jogo, ~6,7 mil tufos submetidos perto do largo.
- [x] T8 Plano de mar com `IslandWaterMain` encostado no atual (x 300–600); fundo descendo e escurecendo longe da costa.
- [x] T9 `Cais_Modular_171` na ponta do cais e cópias dos dois barcos (`MooredBoat`, mesmo material).
- [x] T10 Ilha atual idêntica à do commit (comparação de 6.214 transforms: posição, giro, ativo).
- [x] T11 Vistas (`v3-*.png`, `jogo-cais.png`, `jogo-vila.png`), `orbita-ilha-v3.mp4`, parecer na spec.

## Rodada 2 (09/12/2026, pedidos do Bruno)

- [x] T12 Gomes (L3) na altura original com a escada, a rampa e as colisões da varanda da L3 da ilha atual (cópias na mesma pose); lote 7,6 × 9,0, ≥ 1 m do caminho. Só na cópia da v3: guarda de colisão 15 cm para fora e colisor das paredes sem a faixa do corrimão (`L3_Paredes_ColisaoV3.asset`), porque a folha aberta da porta deixava 0,58 m de passagem (a L3 da ilha atual tem o mesmo bloqueio e não foi tocada). Sobe, entra e sai; corrimão segura.
- [x] T13 Grama cobrindo toda a área verde (Grama e Mata, inclusive quintais fora da planta das casas): 59,8 mil tufos; mesmo CoastalGrass (instancing, culling por frustum e distância), sem mudança de código compartilhado. Medição antes/depois em `evidencias/rodada2-medicoes.md`.
- [x] T14 Chão verde e areia da v3 com as mesmas camadas de terreno da ilha atual (Grass/CoastalGround e BeachSand) e o mesmo material de terreno.
- [x] T15 805 flores (533 em manchas pela área verde, fora de caminhos, portas, lotes e largo).
- [x] T16 Vistas: `jogo-gomes-escada.png`, `jogo-vila.png`, `longe-sul.png`, `longe-vila-campo.png`; referência `ref-ilha-atual-grama.png`.

## Rodada 3 (09/12/2026, pedidos do Bruno: grama, água, noite)

- [x] T17 Grama "que não aparece": no jogo ela aparece (13 mil tufos desenhados perto da vila). A captura do MCP (`capture game_view`) renderiza a câmera de novo e perde o `Graphics.RenderMeshInstanced`; as capturas agora usam `ScreenCapture` no fim do quadro. Nenhum código de grama mudou. Ver `jogo-vila.png`, `jogo-grama-perto.png`.
- [x] T18 Água: a cor do mar vem da profundidade, e o fundo da v3 inteiro ficava a −2,5 m (o piso da ilhota prendia todo o fundo nessa cota), o que fazia um retângulo claro no mar. Agora o fundo desce a −16 m perto da costa, uma rampa (`FundoMarV3`) continua até −40 m, o mar usa a mesma malha densa `SeaGrid` da ilha atual e cobre x 300–1100. O material `IslandWaterMain` e o mar da ilha atual não mudaram. Ver `mar-cais.png`, `mar-praia.png`, `longe-sul.png`.
- [x] T19 Noite: mesmo `VillageNightLights` ligado ao mesmo `CoastalDayNight`; 13 luminárias de janela/galpão copiadas da casa igual da ilha atual (mesma pose relativa), lampião do cais e 13 lampiões nas ruas e no largo. 27 luzes acesas às 21h30. Ver `noite-vila.png`, `noite-cais.png`, `noite-longe-vila.png`; referência `ref-ilha-atual-noite-cais.png`.
- Play Mode com a câmera do jogo ("Começar o jogo na ilha v3"): Console sem erros. Menus novos: "Refazer só o mar da ilha v3" e "Refazer só as luzes da noite da ilha v3".
