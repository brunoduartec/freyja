# Plano — 183 túnel da mina até a ilhota

1. Peças em `Source/Blender/Tunel183/exportar.py` (11 FBX em `Art/Environment/Tunel183/`), materiais por `Tools/Tunel183/ImportMaterials.cs` (rocha e chão da mina próprios, escurecidos; boca e alçapão com a pedra clara de fora).
2. `Tools/Tunel183/layout.py` → `montagem.json` (53 peças): descida 3,6 m, túnel 1 (11 trechos de 1,8), sala 5,4, túnel 2 (11 trechos), subida 3,6 = 52,2 m. Objetos da página 22 com os túneis esticados 2,2×.
3. `Tools/Tunel183/Assemble.cs` → `Prefabs/Tunel_183.prefab`: 7 lampiões (luz pontual), 2 rampas lisas nas escadas, 4 marcadores de passagem e `VolumeSubterraneo`.
4. Runtime: `PassagemMina` (zona local, escurece, leva ao destino, clareia; trava comum de ~2 s) e `VolumeSubterraneo` + `CaisSessionController.SafeVolumes` (o resgate de queda não puxa o jogador de dentro do túnel).
5. Gerador: `BuildTerrain174.Tunel183.cs` (`PlaceTunnel183`, chamado no Build): túnel a −24 m sob a linha boca da ruína → (−1, 92) na ilhota; alçapão e chegada na ilhota pelo chão real; liga as 4 passagens. `SyncMinaMouth` liga/desliga o túnel com a ruína modular.
6. Ruína 179: a porta pregada vira `t/boca_mina_ruina` (boca aberta).
