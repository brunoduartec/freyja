# Preset Rue Valley como padrão e água desenhada

**Branch**: `210-agua-desenhada` (a partir de `main`, 573432f6)
**Data**: 2026-12-15
**Estado**: aprovada pelo Bruno em 2026-12-15 (base A, raso da B, noite da C); implementada, aguardando avaliação

## Pedido

"Garanta que o preset rue valley seja o padrão e ajuste o shader de água. Não está dando pra ver as ondas. Quero que seja uma água muito bonita."

## Fatos observados

- Com o preset ligado, o mar perto da praia parece areia granulada com manchas turquesa, sem cristas nem espuma (`evidencias/antes-praia.png`, às 12 h, com a câmera afastada ao dobro do preset para mostrar mais mar).
- Causa principal: `IslandWater.shader` usa `LinearEyeDepth`, fórmula de câmera em perspectiva. O preset usa câmera ortográfica; a espessura calculada dá zero. A água fica na opacidade mínima (22%) e perde cor de fundo, espuma de contato e espuma junto aos objetos.
- Causa secundária: as ondas têm 6,5 cm de altura, cristas com cerca de 7 m ou mais entre si e variação de brilho de 20%. O enquadramento do preset mostra cerca de 14 m de mar, então cabem umas duas ondas fracas.
- O preset não é o padrão: a cena salva `CaisVisualProof` com os efeitos antigos (AO, Bloom, Grade, Ink), e o Rue Valley só entra pelo botão do painel F4.
- `CaisVisualProof` e a câmera do preset só compilam no Editor e em builds de desenvolvimento.

## Direção visual proposta

Base **A (A Short Hike)**: linhas de onda nítidas e borda de espuma. Raso turquesa de **B (Sea of Stars)**. Noite escura com reflexos das luzes de **C (DREDGE)**.

## Requisitos

- **RF-001**: `Ilha_Principal` inicia com o preset Rue Valley completo (efeitos e câmera), sem abrir o F4, no Editor, em build de desenvolvimento e em build final. O painel F4 continua só em desenvolvimento.
- **RF-002**: A profundidade da água é calculada corretamente em câmera ortográfica e em perspectiva (as conversas usam perspectiva).
- **RF-003**: Cor em faixas do raso turquesa ao fundo azul-petróleo. O fundo do mar aparece só no raso.
- **RF-004**: Linhas de crista claras, finas e em movimento, com várias visíveis ao mesmo tempo no enquadramento do preset, sem repetição evidente.
- **RF-005**: Espuma avança e recua na praia e contorna pilares, pedras e barcos.
- **RF-006**: Brilhos de sol de dia; tons quentes no entardecer; à noite, mar escuro com cristas legíveis e reflexo da lua e dos lampiões próximos.
- **RF-007**: Ondas respondem ao vento existente. Barcos atracados continuam coerentes com a altura da água.
- **RF-009** (acrescentado na verificação): em interiores, a câmera de ombro assume enquanto o jogador estiver escondido pelo telhado.
- **RF-008**: Built-in, sem pacotes ou assets novos. Terreno, ilha e interações preservados.

## Aceite

- Capturas em Play Mode na praia e no cais, às 12 h, 18 h e 22 h, comparadas com o "antes".
- Cristas e espuma visíveis em movimento, sem cintilação com o filtro de pixels.
- Conversa em perspectiva sem erro visual na água; Console sem erros novos.
- Custo de quadro registrado antes e depois.

## Fora do escopo

Simulação física, natação, chuva na água e poços ou cubas de interiores.
