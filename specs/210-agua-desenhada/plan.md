# Plano — 210 Água desenhada e Rue Valley padrão

## Preset padrão (RF-001)
- `CaisVisualProof` compila em todas as builds e aplica o Rue Valley no `Start`, por cima dos valores antigos salvos na cena (a cena não é editada). Painel F4, medição de custo e atalho ficam sob `UNITY_EDITOR || DEVELOPMENT_BUILD`.
- `CaisCameraRig`: modo ortográfico sai da guarda de desenvolvimento. `SnapToView` passa a posicionar a câmera de imediato também nesse modo (abertura e teletransporte sem deslizar). O título e as conversas continuam em perspectiva por `ShowConversation`.

## Água (RF-002 a RF-007)
- Reescrever `IslandWater.shader`, mantendo nome, GUID, propriedades usadas por `MooredBoat` (`_WaveHeight`) e a fórmula do deslocamento.
- Profundidade: função única para ortográfica/perspectiva (`unity_OrthoParams.w`); cor pela profundidade vertical até o fundo.
- Cor em 3 faixas com borda recortada por ruído; opacidade alta já no raso médio.
- Cristas: isolinhas de ruído deformado, com espessura em metros calculada pelo gradiente, falhas no traço e deriva pelo vento; faixas de ondulação dão volume.
- Espuma: linhas que avançam e recuam por profundidade na areia; contorno por profundidade e normais em pilares, pedras e barcos.
- Luz: brilho do sol recortado; à noite, reflexo da lua e até 8 lampiões próximos, enviados por `WaterLightReflections` (novo, criado em execução).

## Riscos
- Linhas cintilarem com o filtro de pixels: espessura mínima em pixels e atenuação quando distantes.
- Contorno de tinta do preset desenhar o fundo do mar sobre a água opaca: conferir na captura.
- Interiores com câmera ortográfica (T029 da 208) ainda sem avaliação: conferir e relatar.
