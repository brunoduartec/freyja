# Tarefas — gerador independente da ilha antiga

## Preparação
- [X] T001 Confirmar projeto e cena no Unity; proteger arquivos compartilhados e registrar referência em `specs/199-gerador-independente/evidencias/`.

## US1 — Gerar a ilha sem raízes antigas

Aceite independente: numa cópia sem raízes antigas, gerar a v3 equivalente à referência e repetir sem diferenças.

- [X] T002 [US1] Fixar referências de camadas e material em `Freyja/Assets/_Project/Editor/Terrain174/BuildTerrain174.cs`.
- [X] T003 [US1] Fixar propriedades do mar em `Freyja/Assets/_Project/Editor/Terrain174/BuildTerrain174.Ambiente175.cs`.
- [X] T004 [US1] Extrair prefabs dos barcos em `Freyja/Assets/_Project/Prefabs/` e registrar poses relativas em `specs/174-terreno-ilha-v3/layout.json`.
- [X] T005 [US1] Extrair e aplicar preset de grama em `Freyja/Assets/_Project/` e `Freyja/Assets/_Project/Editor/Terrain174/BuildTerrain174.Ambiente175.cs`.
- [ ] T006 [US1] Extrair luminárias e preset de luz e registrar poses no layout em `specs/174-terreno-ilha-v3/layout.json`.
- [X] T007 [US1] Extrair anexos dos Gomes em prefab em `Freyja/Assets/_Project/Prefabs/` e ajustar origem em `specs/174-terreno-ilha-v3/layout.json`.
- [X] T008 [US1] Remover leituras de raízes antigas em `Freyja/Assets/_Project/Editor/Terrain174/`.
- [ ] T009 [US1] Gerar em cópia sem raízes antigas e comparar contagens, poses e materiais em `specs/199-gerador-independente/evidencias/`.
- [ ] T010 [US1] Gerar duas vezes e comparar relatório e contagens em `specs/199-gerador-independente/evidencias/`.

## Finalização
- [ ] T011 Verificar compilação, Console e preservação da cena principal; registrar evidências em `specs/199-gerador-independente/tasks.md`.
- [ ] T012 Revisar arquivos e registrar o estado da entrega em `specs/199-gerador-independente/tasks.md`; a spec aprovada exclui merge e push.

Dependências: T001 antes de T002–T008; T009 depende de T002–T008; T010 depende de T009; T011–T012 encerram a entrega. A spec descreve uma única história e o MVP corresponde à entrega completa.

Evidências: `evidencias/validacao.txt`, relatórios e listagens registram extração, compilação e comparação. T009 permanece aberta: a comparação não cobre escala, hierarquia, estado ativo nem propriedades de todos os componentes. T011 permanece aberta: Console apresenta erros do pacote glTF e de referências de NPC/protótipo na cópia. O prefab composto de luzes difere da organização em arquivos separados descrita na spec. A cena e os dados compartilhados foram restaurados.

Revisão ampliada: `evidencias/comparacao-ampliada.txt` e `evidencias/diferencas-serializadas.txt` registram 32 referências de luz antigas ausentes e diferença de 0,00001 m em barco. Referências de câmera da grama foram corrigidas após a comparação inicial; renderização ainda não comprovada (zero batches na amostra). Repetir determinismo após a correção. Console limpo na cena principal; na cópia sem raízes, faltam referências de 15 NPC hosts e do protótipo.
