# Validação — 185 (09/12/2026)

- **Peças:** 8 FBX novos em `Art/Environment/CasaFaria185`, remapeados para materiais existentes (`models=8 embeddedMaterials=0`). Prefab `Casa_Faria_185` com 205 peças.
- **Lote:** gerador com a casa modular ativa no lote "Faria (Teresa)" (ocupa 6,15 × 8,27 em lote de 6,8 × 9,0, `cabe: true`); B3 desativada no lote.
- **Menu:** `Freyja/Casa Faria 185` restaura a B3 (com a luz de janela dela) e volta à casa nova (três janelas acesas: quarto de Teresa, quarto de Clara, escrivaninha).
- **A pé (Play Mode, CharacterController do jogador):** chegada pela grama, porta, cozinha, quarto de Teresa, entre a mesa e a parede, fogão, despensa, lavabo, escada (sobe a 2,64), circulação, sótão (o vão da escada barra), quarto de Clara, desce, sai: PASSOU. O armário de 0,7 m só se vê da porta (registrado na spec).
- **Correções durante o teste:** muro de arrimo na frente da porta (lote aprofundado para 9,0); parede do vão encostada no lance (passou para a linha 6,2–6,3); estoque da despensa fechando a passagem (mais raso, porta de 0,8).
- **Console:** sem erros novos (só os de meta do glTF de antes e avisos do Unity AI). Ilha atual sem mudança de código ou cena.
- **Fotos** (câmera do jogo): `evidencias/fachada.jpg`, `cozinha.jpg`, `teresa.jpg`, `clara.jpg`, `sotao.jpg`, `noite.jpg`; plantas vistas de cima: `planta_terreo.jpg`, `planta_superior.jpg`.
- **Página privada:** https://claude.ai/artifact/7a1WDa83BCncuRMLozruCZ. Medidores ao fim: 5 h 55%, semana 68%.
- **Pendências:** a queda de 1,9 m à esquerda da porta (para o largo) continua com o muro do gerador; as folhas de janela do kit abrem para dentro e aparecem soltas no quarto de Teresa.

## Ajuste de 10/12/2026: a Cecília não mora mais aqui
- Saiu o catre do sótão (o FBX `catre_dobravel` fica na pasta, sem uso). No lugar: mesa do kit (escala 1,2), cadeira, grupo de livros e lanterna como canto de leitura de Teresa. 207 peças, 41 assets em uso.
- Prefab remontado pelo `Assemble.cs`. A pé (Play Mode): mesmo percurso, mesmo resultado; o vão da escada barra e o armário de 0,7 m continua só visível da porta.
