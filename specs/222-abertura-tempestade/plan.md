# Plano 222

- **`OpeningSequence`** (objeto `Abertura` na `Ilha_Principal`) conduz os planos, o clarão, os sons e o pulo. "Novo jogo" e o F3 chamam `Play()`.
- **Mar da tempestade:** malha própria criada ao tocar, longe da ilha, com o shader da 210 e o material `Mar_Tempestade`. `SeaSwell` concentra a conta da onda, usada também por `MooredBoat`.
- **Céu e luz:** alterados em `LateUpdate`. `CoastalDayNight` refaz tudo a cada quadro, então nada precisa ser desfeito.
- **Elenco:** figurantes com `BoatPassenger` (clipes de sentar e andar, pés e mãos ajustados por código). Jogador e moradores ficam ocultos durante a cena.
- **Bote:** variante danificada gerada por `Source/Blender/Barcos/danificar_bote.py`. O bote atracado usa essa malha e fica com a proa para terra.
- **Galo:** `DayTransitionSequence.PlayDawn` e `SkipDawn`, sem duplicar a sequência da 221.
- **Dia 1:** a hora inicial da cena passa de 10h30 para 7h54, para as 8h não exigirem a volta pela meia-noite.
