# Tasks: Primeira atividade profissional de NPC

**Input**: Design docs em `specs/096-npc-first-professional-activity/`

**Prerequisites**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/activity-content-contract.md`, `quickstart.md`

**Organization**: Tarefas agrupadas por jornada. Evidência Play Mode não pode ser substituída por mocks ou testes de loader.

## Phase 1: Inspeção e baseline

- [x] T001 Inspecionar pelo Unity MCP a cena principal, NPC ativo e Avatar/Animator, slots Smart Object do cais, componentes atuais e estados do Console; registrar achados em `specs/096-npc-first-professional-activity/evidence/baseline.md`. Evidência: Unity 6000.3.25f1, cena principal ativa/limpa; três NPCs com controller completo e Avatar Humanoid válido; nenhum Smart Object no cais; baseline Console sem falha de compilação e com erros preexistentes registrados.
- [x] T002 Após autorização do usuário à EULA padrão, importar pelo Unity Asset Library oficial somente o grupo de pesca feminina: 9 FBX/5,931,037 bytes em `Freyja/Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing/`, sem sobrescritas. Versão 2.2, licença Extension Asset e paths documentados em `research.md`.
- [x] T003 Inspecionar clips/rigs importados e selecionar loop real compatível; revisar contrato e modelos/adaptadores em `Freyja/Assets/_Project/Scripts/NpcScheduling/Execution/` e `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/` para confirmar se equipar prop requer extensão mínima. Evidência: `Fishing01 - Loop` Humanoid, 4 s, loop importado e sem motion curves; Begin/Stop curtos e finitos. O Core não tem hold configurável, restaurava sempre `stand_up`, e a integração não possui attachment/tool; extensão limitada é necessária e documentada no contrato.

## Phase 2: User Story 1 — Pesca guiada pela rotina (P1)

**Goal**: Um NPC ativo executa `fish` no cais com ferramenta e animação real durante compromisso salvo.

**Independent Test**: Rotina salva em Schedule Editor → novo Play Mode → reserva/movimento/alinhamento/prop+loop → fim da janela/cleanup → próxima atividade, observado pelo Debug Monitor e Game View.

- [x] T004 Criar vara de pesca low poly e prefab reutilizável em `Freyja/Assets/_Project/` com escala/pivot/offset compatíveis; preservar `.meta` e registrar origem em `specs/096-npc-first-professional-activity/research.md`. Evidência: `Art/Props/Fishing/LowPolyFishingRod.prefab` e malha/materials Unity nativos; escala da instância 0.01 no NPC por conta do `lossyScale` das mãos.
- [x] T005 Configurar ponto e capability de pesca no Smart Object real do cais na cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, com approach navegável, pose e orientação; usar IDs estáveis e preservar outros slots. Evidência: `pier_fishing/fish`, região `pier`; reserva, `PathComplete`, alinhamento e ocupação observados no Play Mode.
- [x] T006 Acrescentar apenas a operação mínima reutilizável de equipar/desequipar na integração Unity de execução, se T003 confirmar a lacuna; parentear à mão configurada, exigir ownership de execução e limpar em término, cancelamento, falha, timeout, disable e destroy. Manter `NpcScheduling/Execution` independente de Unity. Evidência: `hold_animation`, `equip_prop`/`unequip_prop` com propriedade por execução e cleanup idempotente; término natural observado. Cenários de interrupção estão separados em T012 e não foram executados.
- [x] T007 Associar o clip selecionado a semantic ID via perfil/binding de animação do NPC compatível; configurar loop/root motion sem alterar clips/controllers de terceiros ou protagonistas. Evidência: binding `fish_begin`/`fish_loop`/`fish_stop` ao pacote oficial; loop real observado na mão do Ivo, sem root motion.
- [x] T008 Cadastrar a receita `fish` em `Freyja/Assets/_Project/NpcScheduling/Data/execution/recipes.json`, combinando operações existentes para reservar antes do movimento, alinhar/ocupar, equipar, animar/esperar, desequipar, sair e liberar; manter ordem/ownership dos contratos. Evidência: receita `fish` única; loader aceita a receita e a sequência executada em Play Mode terminou sem reserva órfã.
- [x] T009 Usar `Freyja > NPC > Schedule Editor` em Edit Mode para salvar `fish` e destino na rotina JSON canônica de um NPC ativo, com atividade conhecida posterior; confirmar carregamento no ciclo normal de Play Mode e descoberta dinâmica como executável. Evidência: menu aberto; `NpcScheduleEditorWindow.Save()` aplicado via Session/Repository do Editor; JSON de `world_ivo` carregado em Play Mode, `fish -> pier` resolvido e `sit` posterior iniciado. A apresentação visual da janela não foi capturada.
- [x] T010 Executar testes Unity EditMode/PlayMode relevantes e `dotnet run --project Tools/NpcScheduleSimulator -- --test`; registrar resultados reais em `specs/096-npc-first-professional-activity/evidence/test-summary.md`. Evidência: EditMode focado PASS; simulator PASS, 174 assertions; cinco fixtures Unity PlayMode PASS; ciclo/cleanup/rotinas reais descritos separadamente.
- [x] T011 Em Play Mode real, observar mais de um ciclo do loop, encerramento por fim de janela, prop removido, reserva liberada e próxima atividade iniciada; guardar snapshot Debug Monitor e capturas Game View em `specs/096-npc-first-professional-activity/evidence/`. Evidência: loop oficial contínuo, clip Stop na transição, prop removido, `pier_fishing/fish=Available`, Ivo em `sit` no banco leste; capturas `ivo-fishing-loop-final.png`, `ivo-fishing-debug-monitor.png`, `ivo-next-sit-final.png`, `ivo-next-sit-debug-monitor.png`.

## Phase 3: User Story 2 — Reutilização e cleanup (P2)

**Goal**: A atividade é reutilizável por segundo NPC compatível e falhas/interrupções não deixam recursos órfãos.

**Independent Test**: Executar mesma configuração em segundo Avatar compatível; testar cancelamento, disable, disputa de slot e destino sem path, observando limpeza e reason code.

- [x] T012 Validar cancelamento e desativação/destroy durante execução, disputa e caminho inacessível; reutilizar EditMode/PlayMode tests existentes em `Freyja/Assets/_Project/SmartObjects085/Tests/` e `Freyja/Assets/_Project/NpcAnimation091/Tests/`, acrescentando somente cobertura necessária e registrar snapshots em `specs/096-npc-first-professional-activity/evidence/`. Play Mode real: cancel, disable e destroy enquanto `fish`/`wait` com prop; slot voltou Available. Fixtures PlayMode PASS: cancelamento isolado, conflito de slot, approach inalcançável, owner disable/destroy e GameObject disable; evidência JSON `p07-fish-*`.
- [x] T013 Executar atividade com outro NPC Humanoid compatível quando disponível e regressões `idle`/`wander`/`sit`; validar compilação/Console, preencher matriz P01–P09 e escrever guia de 5–8 passos e recomendação em `specs/096-npc-first-professional-activity/report.md`. Helena executou fish/loop/prop em configuração genérica temporária; Helena executou também wander/Walk e idle/Idle em Play Mode; sit foi observado no ciclo de Ivo. Rotinas temporárias restauradas byte a byte; relatório contém matriz P01–P09 e guia de 7 passos.

## Dependencies

- T001 precede T003–T009 para confirmar alvos e baseline.
- T002 (concluída) precede T003 e T007; agora a inspeção usa os clips importados oficialmente.
- T003 decide se T006 é necessário e qual configuração será aplicada por T007/T008.
- T004–T009 precedem T010/T011.
- T012/T013 usam a atividade integrada de T004–T011.

## Implementation Strategy

1. Confirmar importação/clip e alvos reais antes de modificar cena.
2. Integrar uma única fatia `fish` com asset, Smart Object, receita e schedule; manter código novo mínimo.
3. Validar ciclo normal separadamente das interrupções e regressões.
4. Se o pacote/clip não puder ser obtido ou validado, registrar bloqueio sem alegar aceite visual; ainda assim entregar evidência do trabalho realizado e instrução manual necessária.
