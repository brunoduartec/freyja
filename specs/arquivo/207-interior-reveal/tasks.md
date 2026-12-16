# Tarefas — POC de revelação de interiores

## Preparação

- [x] T001 Confirmar Editor, cena ativa e referência de Console em `Tools/MCP/README.md`.

## Casa e percurso

- [x] T002 [US1] Montar a casa e os componentes de exploração em `Freyja/Assets/_Project/Scenes/InteriorRevealPOC.unity`.
- [x] T003 [US1] Aplicar níveis de ocupação e restauração em `Freyja/Assets/_Project/Scripts/Prototype/InteriorRevealExperiment.cs`.

## Comparação em execução

- [x] T004 [US2] Implementar tratamentos, grupos, seleção, câmera e painel em `Freyja/Assets/_Project/Scripts/Prototype/InteriorRevealExperiment.cs`.

## Integração

- [x] T005 [US3] Verificar locomoção, portas, colisão, navegação, interação e Console e registrar em `specs/207-interior-reveal/validation.md`.

## Avaliação visual

- [x] T006 [US4] Capturar dez situações da Game View em `specs/207-interior-reveal/captures/`.
- [x] T007 [US4] Comparar tratamentos e confrontar avaliações da banca em `specs/207-interior-reveal/validation.md`.

## Entrega

- [x] T008 Atualizar roteiro em `specs/207-interior-reveal/quickstart.md` e integrar a branch validada à main.

### Verificações da T005

- [x] Cruzar os dois vãos, testar recuo, colisão e restauração nas seis combinações de tratamento e alcance.
- [x] Confirmar rota de Artur pela sala, quarto e pátio com jogador fora. A NavMesh recalculada passou nas três etapas.
- [x] Confirmar ausência de aviso na soleira interna e fora da parede oeste com alcance local de 1,10 m.
- [x] Sentar e levantar no banco da sala.
- [x] Banco do quarto corrigido. Ambos chegaram a InUse e voltaram a Idle. Console com zero erros. [Resultado MCP](play-mode.json).
- [x] Registrar o roteiro de uso em [quickstart.md](quickstart.md). Branch integrada à main local e ancestralidade verificada em 15/12/2026.

## Avaliação do usuário

- [x] Registrar a preferência por muretas de 20 cm com revelação da casa inteira ao entrar em [validation.md](validation.md#preferência-após-o-teste-de-15122026).
