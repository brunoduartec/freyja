# Validação — 183 (Play Mode, 2026-12-09)

Teste a pé com o CharacterController do jogador (`cc.Move`), em fases separadas porque a passagem leva alguns quadros:
- Ida: diante da boca da ruína → entra na boca → escurece → pé da descida (−24 m). Túnel 1, contorna o vagonete, sala, diante da placa, túnel 2, pé da subida, sobe → escurece → chega na ilhota ao lado do alçapão. **PASSOU**.
- Parede: andar para y 0,5 parou em y 2,16 (corredor 1,8–3,6, raio da cápsula) — a parede barra.
- Volta: anda até o alçapão → escurece → pé da subida; túnel 2, sala, túnel 1, sobe a descida → escurece → dentro da ruína, de costas para a boca (local 6,30 / 3,90). **PASSOU**.
- Resgate de queda: 0 recuperações em todo o percurso (antes do `VolumeSubterraneo` o jogador era puxado de volta ao cais).
- Console: 0 erros (`groundTruth.consoleErrors = 0`); 1 aviso antigo.

Ajustes feitos durante o teste: vagonete estreitado para 0,8 m (bloqueava o corredor); rocha e chão escurecidos (pareciam corredor de casa).

Limites: placa sem interação; sem som; o túnel não passa sob nenhuma checagem de oclusão (é só um volume enterrado, invisível de fora). A chegada na ilhota fica a ~1,7 m abaixo do alçapão (encosta).
Fotos: `evidencias/` boca, descida, tunel1, sala, tunel2, ilhota.
