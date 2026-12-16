# Tarefas — Cobertura vegetal da ilha

## Preparação

- [x] T001 Confirmar a cena principal ativa, sem alterações pendentes, pelo MCP do Unity em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.

## US1 — Ver cobertura baixa em toda a ilha

- [x] T002 [US1] Expandir a grama ao solo plantável com os filtros de superfície e exclusão em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
- [x] T003 [US1] Distribuir grupos irregulares de arbustos baixos, assentados no solo, em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.

## Verificação e entrega

- [x] T004 Conferir cobertura, Console e percurso em Play Mode conforme `specs/163-cobertura-vegetal/quickstart.md`.
- [x] T005 Integrar a entrega validada à main e registrar o resultado em `specs/163-cobertura-vegetal/tasks.md`.

## Evidência de implementação

Após reabrir a cena salva no Unity, a implantação contabilizou 6.536 tufos novos em 134 regiões e 94 arbustos em 38 grupos. Os novos arbustos medem entre 46,1 e 77,0 cm e têm zero colisores. A cena contém apenas os registros da nova vegetação e o vínculo com o grupo pai. O perfil suplementar foi gravado em `Freyja/Assets/_Project/Art/Environment/Vegetation/Grass029/IslandDensity078.asset`.

## Evidência de validação

- [Vista geral](evidencias/01-vista-geral.png) com toda a grama instanciada para a captura. A textura de solo continua visível nas margens de circulação e nas faces periféricas expostas.
- Capturas com a câmera do jogo e o LOD normal na [subida do cais](evidencias/02-subida-do-cais.png), na [vila](evidencias/03-vila.png) e na [crista](evidencias/04-crista.png).
- Em Play Mode, o controlador do jogador percorreu 18 pontos de passagem consecutivos entre o cais, a vila e a crista, chegando a até 12 cm dos alvos e sem reposicionamentos durante o trajeto. Três pontos adicionais na crista também foram percorridos. Uma tentativa direta fora da rota terminou a 88 cm do alvo e encontrou apenas terreno na consulta de colisão próxima.
- O Editor confirmou compilação. O Console registrou mensagens do transporte da integração Unity, metadados ausentes no pacote UnityGLTF e um argumento de captura que foi corrigido. Nenhum erro foi atribuído à vegetação ou ao percurso. As interações individuais não foram testadas exaustivamente.
- Entrega integrada localmente à `main` por fast-forward.
