# Tasks: Biblioteca organizada e atualização direta no Unity

**Input**: Design documents from `/specs/108-studio-selection-ux/`

**Prerequisites**: `spec.md`, `plan.md`, `research.md`, `data-model.md`, `contracts/`, `quickstart.md`

**Tests**: Não criar framework ou suíte nova. A aceitação usa testes Node existentes, recompilação/Console do Unity e os cenários manuais do quickstart.

**Organization**: Tarefas agrupadas pelas três histórias; a história de seleção e a de aplicação formam o incremento P1, e os destinos/organização P2 concluem a biblioteca por categoria.

## Phase 1: Setup

**Purpose**: Registrar o estado atual e preparar uma migração reversível sem tocar na cena ou nas configurações locais antes do inventário.

- [X] T001 Capture o baseline da branch, alterações locais, pastas configuradas, outputs atuais, GUIDs e cena principal em `Freyja/ProjectSettings/FreyjaStudioFolders.json`, `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` e `Tools/FreyjaStudioProof/previews/`.
- [X] T002 Crie o inventário de assets próprios a mover e referências de path literal em `Freyja/Assets/_Project/Art/`, `Freyja/Assets/_Project/Prefabs/`, `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs` e `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`; liste GUIDs e exclua explicitamente pastas de terceiros.

---

## Phase 2: Foundational

**Purpose**: Fixar taxonomia, destinos e contratos compartilhados antes de mover assets ou implementar o aplicar automático.

- [X] T003 Defina o esquema de fontes e saídas separadas para animações/props, defaults e validação de pastas em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs`, `Freyja/ProjectSettings/FreyjaStudioFolders.json` e `specs/108-studio-selection-ux/contracts/`.
- [X] T004 Feche estados, correlação por revisão, conflito, retry e idempotência entre browser, serviço e Editor em `specs/108-studio-selection-ux/contracts/save-and-apply.md` e `specs/108-studio-selection-ux/contracts/preparation-flow.md` antes de implementar ambos os lados.

**Checkpoint**: pastas de origem e saída não se confundem; bridge aceita só IDs/revisões conhecidos, nunca paths arbitrários.

---

## Phase 3: User Story 1 — Encontrar recursos pela categoria (Priority: P1)

**Goal**: Localizar personagem, animação compatível e prop de gameplay sem misturar templates, cenário ou recursos compartilhados.

**Independent Test**: Configurar um perfil suportado, localizar/preparar um clip e prop por caminho, carregar a combinação na prévia e confirmar que seleção/prévia não aplica nada à cena.

### Implementation

- [X] T005 [US1] Crie a estrutura de pastas para personagens, animações próprias, props de gameplay, recursos compartilhados e `Environment/Templates/{Walls,Floors,Ceilings}` em `Freyja/Assets/_Project/Art/`.
- [X] T006 [US1] Mova os assets próprios listados no inventário usando o Editor, mantendo `.meta`/GUID e agrupando arquivos auxiliares de cada asset em `Freyja/Assets/_Project/Art/` e o prefab de origem de Ivo em `Freyja/Assets/_Project/Art/Characters/`.
- [X] T007 [US1] Atualize paths literais, constantes e defaults afetados pela migração em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`, `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs` e nos pontos encontrados no inventário; preserve referências serializadas por GUID.
- [X] T008 [US1] Classifique candidatos por pasta/categoria explícita, filtre templates, materiais e texturas do fluxo de props de mão e exiba origem/tipo para nomes duplicados em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs` e `Tools/FreyjaStudioProof/app.js`.
- [X] T009 [US1] Complete a jornada personagem → animação compatível → prop, inclusive estado sem perfil, sem clip compatível, item não preparado e troca com rascunho sujo em `Tools/FreyjaStudioProof/index.html`, `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/styles.css`.

**Checkpoint**: nenhum template de parede, chão ou teto aparece como prop de gameplay; a combinação compatível carrega sem aplicar à cena.

---

## Phase 4: User Story 2 — Salvar e atualizar o encaixe no jogo (Priority: P1)

**Goal**: Um clique em Salvar persiste a revisão e solicita sua aplicação ao binding de gameplay certo, com status confirmado pelo Unity.

**Independent Test**: Salvar na cena principal limpa em Edit Mode; verificar a revisão aplicada a `world_ivo`, repetir sem mudanças, criar divergência local, manter Unity e depois substituir com revisão confirmada.

### Implementation

- [X] T010 [P] [US2] Implemente operação autenticada de aplicação e consulta de status; valide que documento/revisão/amostra existem e enfileire somente esses identificadores mais request ID no bridge, sem aceitar caminhos do cliente, em `Tools/FreyjaStudioProof/server.mjs`.
- [X] T011 [P] [US2] Faça o monitor do Editor consumir uma revisão, conferir que ainda é a revisão salva, exigir Edit Mode/cena principal limpa e resolver o binding único `world_ivo`; responda `failed`, `conflict` ou `pending` com diagnóstico em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs`.
- [X] T012 [US2] Reutilize o importer para aplicar sem seletor manual, validar manifesto/rig/hash, aplicar por Undo, salvar a cena e retornar `already-applied` sem nova mutação em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofAttachmentImporter.cs`.
- [X] T013 [US2] Implemente resolução de conflito `keep`/`replace` referenciada pelo estado/hash apresentado; revalide o hash antes de substituir e não altere o destino se o usuário cancelar em `Tools/FreyjaStudioProof/server.mjs` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs`.
- [X] T014 [US2] Após salvar com sucesso, chame a operação autenticada de aplicação e conduza a confirmação; apresente separadamente `Salvo`, `Aplicando`, `Aplicado`, `Conflito` e falha/expiração, com retry da mesma revisão e proteção contra respostas atrasadas em `Tools/FreyjaStudioProof/app.js` e `Tools/FreyjaStudioProof/index.html`.

**Checkpoint**: a página só mostra `Aplicado` após resposta do Editor para a mesma revisão e destino; falha mantém o documento salvo.

---

## Phase 5: User Story 3 — Organizar assets e destinos de saída por categoria (Priority: P2)

**Goal**: Manter templates de ambiente fora dos props de mão e deixar visível/configurável onde cada catálogo JSON preparado é gravado.

**Independent Test**: Configurar destinos separados, preparar clip e prop, conferir os dois JSONs em suas pastas e comprovar que itens ambientais não entram na saída de props.

### Implementation

- [X] T015 [P] [US3] Adicione seletores/validação para pastas de saída de animações e props sob `Assets`, preservando as escolhas de origem, em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs`, `Freyja/ProjectSettings/FreyjaStudioFolders.json` e `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofApplicationMonitor.cs`.
- [X] T016 [P] [US3] Gere `animations.json` e `props.json` separados com identidade, origem, compatibilidade/medidas e referência de prévia; grave atomicamente no destino configurado e mantenha o GLB/source-catalog do viewer no cache em `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofExporter.cs`.
- [X] T017 [P] [US3] Mostre origem e destino de cada categoria, ofereça correção se destino estiver ausente/inválido e explique a diferença entre catálogo de saída, documento de encaixe e cache de preview em `Tools/FreyjaStudioProof/app.js`, `Tools/FreyjaStudioProof/index.html` e `Tools/FreyjaStudioProof/styles.css`.

**Checkpoint**: cada saída aparece em seu destino, sem misturar categorias nem modificar a fonte do asset.

---

## Phase 6: Polish & acceptance

**Purpose**: Documentar, verificar a migração e aceitar a entrega integrada sem sobrescrever trabalho local.

- [X] T018 Atualize caminhos, categorias, destinos JSON, fluxo Salvar/Aplicar, conflitos e recuperação em `Tools/FreyjaStudioProof/README.md`.
- [ ] T019 Atualize e execute os cenários ponta a ponta de `specs/108-studio-selection-ux/quickstart.md`; rode `npm test` em `Tools/FreyjaStudioProof/`, recompile/inspecione Console Unity e valide referências/guidos de cenas, prefabs e configurações.
  - Evidência parcial (2026-11-30): `npm test` 36/36; recompilação sem erros; Console Unity sem erros/avisos após refresh; Edit Mode 82/82; Play Mode `StudioActionPlaybackTests` 8/8; `.meta` de `Templates/{Ceilings,Floors,Walls}` corrigidos (continham `\n` literal). Pendente: cenários manuais do quickstart (UI/bridge, cena suja, Play Mode água/pesca no Studio) e validação de referências em cenas/prefabs.
  - Evidência 01/12: fluxo Salvar → Aplicar real (Studio Docker + Editor, `ui-save-apply.check.mjs`) revelou e corrigiu dois bugs: (1) `ApplyPrepared` colapsava o Undo depois de `SaveScene` e deixava a cena suja, recusando a aplicação seguinte; (2) o `202` de `/apply` não trazia `sampleId`, e a página abandonava o acompanhamento em "Enviando…". Após as correções: água e pesca mostram Enviando → Aplicando → "Aplicado no Unity · world_ivo / …" → "Salvo e aplicado", cena salva e limpa (15/17; as 2 falhas são a idempotência estrita abaixo). Pendente: cada Salvar gera revisão nova mesmo sem mudança (`saveManaged`), então o 2º Salvar reaplica e grava outra revisão na cena (estado idêntico, mas há diff); conflito Manter/Substituir, cena suja e Editor indisponível não refeitos ao vivo; referências de cenas/prefabs não varridas.
- [ ] T020 Conduza o aceite sem README com cinco participantes e registre conclusão, tempo, ajuda e dúvidas em `specs/108-studio-selection-ux/report.md`.

## Dependencies & Execution Order

### Phase Dependencies

- **Setup**: T001–T002 documentam mudanças existentes e identificam dependências antes de mover qualquer asset.
- **Foundational**: T003–T004 definem as identidades, pastas e protocolo usados pelas histórias; bloqueia a migração, outputs e aplicação automática.
- **US1**: T005–T009 seguem inventário, taxonomia, movimentos, path fixes, classificação e UI.
- **US2**: T010–T014 requerem o documento salvo e o contrato de aplicação; monitor/importer vêm antes da confirmação visual.
- **US3**: T015–T017 depende do esquema de pastas e integração do catálogo; pode começar após T003 e deve terminar antes do aceite final.
- **Polish**: T018–T020 depende das três histórias implementadas.

### User Story Dependencies

- **US1 (P1)**: após T001–T004; estabelece descoberta e classificação que alimentam as demais.
- **US2 (P1)**: após T001–T004 e documento gerenciado existente; não depende do sucesso dos catálogos JSON novos.
- **US3 (P2)**: após T003 e estrutura da US1; adiciona destinos publicados sem mudar o cache consumido pela prévia.

### Parallel Opportunities

- Depois de T003–T004 e da decisão sobre a taxonomia, implementação do servidor em T010 e da resolução Unity em T011 pode avançar em arquivos diferentes, mantendo o contrato estável.
- T017 (exibição de destinos) pode avançar em UI separada enquanto T016 implementa publicação, após o contrato de catálogo por categoria estar fixo.
- T018 documentação pode começar depois de T014/T017 com rótulos e estados estabilizados; T019/T020 são sequenciais de aceite.

## Implementation Strategy

1. Validar inventário e contrato sem alterar cena; fechar taxonomia e paths.
2. Entregar primeiro US1 como biblioteca organizada e compatível.
3. Entregar US2 como fluxo Salvar → aplicar com conflito e confirmação real do Editor.
4. Completar US3 com catálogos JSON separados e destinos visíveis/configuráveis.
5. Executar os cenários, preservar estado local e integrar somente após gates de Unity e aceite concluídos.

## Notes

- Assets de terceiros não mudam de pasta. Movimentos de assets próprios preservam `.meta` e GUID; não duplicar fontes.
- Selecionar ou pré-visualizar não aplica nada ao jogo; somente Salvar dispara aplicação.
- Não criar pacote, serviço adicional ou suporte a rig/atividade genérico.
