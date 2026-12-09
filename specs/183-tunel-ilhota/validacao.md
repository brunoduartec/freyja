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

## Refeito no estilo rústico (09/12/2026)

- Ida: boca da ruína → escurece → pé da rampa → parede barra (para a ~0,6 m do eixo) → pedras do corredor 1 → câmara → diante da placa → pedras do corredor 2 → rampa → ilhota. **PASSOU**.
- Volta: alçapão → túnel 2 → câmara → túnel 1 → sobe a rampa → ruína. **PASSOU**. Console: 0 erros (3 avisos do Editor, alheios).
- Sonda de cápsula a cada 0,25 m no eixo (x 4–48,6): 179 de 179 livres.
- Correções no caminho: escoras sem colisão própria; seção com piso achatado e paredes a prumo; teto mínimo ~2,15 m; colisão da galeria com face única (as faces duplas do visual prendiam o jogador).
- Limites: placa e lampiões sem interação; sem som; a luz do jogador é sempre acesa (regra da lanterna fica no backlog).

## Integração na main (09/12)

- Merges na main: 180-igreja, 183-tunel-ilhota (inclui 182) e 184-inventario-interiores. Conflitos só em `Terrain174.asset` e `Ilha_Principal.unity` (gerados); resolvidos regenerando a ilha v3 pelo gerador.
- Ilha v3 regenerada com as seis construções modulares ativas (Casa Gomes, Venda, Salão, Padaria, Igreja, Ruína) e o túnel 183 ativo.
- Menus de troca conferidos (Igreja, Ruína com o túnel, Padaria): desligar e religar funciona; layout.json sem mudança.
- Play Mode na ilha atual: jogador anda, Console sem erros. Na v3: percurso da igreja (banco barra), túnel ida ruína → ilhota e volta ilhota → ruína: PASSOU. Console: 0 erros (avisos só do Unity AI).
