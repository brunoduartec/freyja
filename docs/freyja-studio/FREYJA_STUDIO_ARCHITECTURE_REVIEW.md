# Freyja Studio · revisão arquitetural

**Retrato de 28/11/2026.** Branch `097-npc-activity-collect-water`, HEAD `242b561`, incluindo alterações locais. As conclusões sobre a coleta de água se aplicam a essa árvore de trabalho. O roadmap é uma proposta para avaliação.

## O que existe e o que vale aproveitar

Os caminhos abaixo são relativos à raiz do repositório. Nas tabelas, **P** designa `Freyja/Assets/_Project/` e **S** designa `specs/`. Os números indicam linhas deste retrato.

| Evidência | O que a inspeção permite concluir | Consequência para o Studio |
|---|---|---|
| E1 · `Freyja/ProjectSettings/ProjectVersion.txt`, `Freyja/Packages/{manifest,packages-lock}.json`, `Tools/MCP/README.md` | Unity 6000.3.25f1, Built-in, pacote Pipeline 1.0.0. UnityGLTF e glTFast ausentes das dependências resolvidas. A consulta de status ao MCP não encontrou Editor alcançável nesta sessão. | É possível revisar contratos em disco. Exportação, importação, câmera e comportamento em Play Mode exigem uma prova posterior. |
| E2 · `P/Editor/NpcAnimation091AssetAudit.cs:26,63`, `S/091-npc-animation-system/{asset-inventory.txt:14,research.md}` | A auditoria enumera prefabs, Avatars e subassets de FBX. A entrega 091 registrou Ivo Humanoid válido com root motion desativado. O inventário filtra nomes e contém clips internos `__preview__`. | Reusar a descoberta, filtrar subassets de preview e identificar cada clip real. Reavaliar o Animator efetivo do NPC da cena ao preparar a amostra. |
| E3 · `P/Resources/NpcAnimation091/SharedResidentProfile.asset:16,44,62`, `P/Art/NpcAnimation091/SharedResident.controller:105,118,302,315`, `P/NpcAnimation091/Runtime/NpcAnimationProfile.cs:32,70` | O ScriptableObject associa ação semântica a estado/camada/modo. O controller associa o estado a uma Motion. `water_collect` → `Water_Collect` → `Armature\|PickUp_Table` em `Assets/ThirdParty/Quaternius/Universal Animation Library/UAL1_Standard.fbx.meta:528`. `fish_loop` usa `Fishing_Loop`. Há file IDs repetidos em GUIDs distintos e IDs assinados maiores que o inteiro seguro de JavaScript. | Exportar o movimento efetivo no Avatar. Manter distintos o ID de atividade, o ID semântico, o estado do Animator e a identidade do clip. |
| E4 · `P/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs:19,51,99,310,334,343`, `P/Scenes/Ilha_Principal.unity:42967`, `P/Art/Props/CollectWater/WaterBucket.prefab` | O adaptador equipa uma instância por execução, exige Avatar Humanoid e usa a mão configurada para pesca e coleta. O balde tem campos próprios de posição, Euler e escala. Na instância configurada, Y local = −0,0007, X = 270° e escala = 0,01. O prefab contém overrides de transformação sobre o FBX. | Conservam-se prefab, pivô, hierarquia e escala herdada. Escrever a mão compartilhada para trocar apenas o balde também atingiria a pesca. Importar no alvo exato. |
| E5 · `P/NpcScheduling/Data/execution/recipes.json:43,54`, `P/Scripts/NpcScheduling/Execution/ActivityRecipeLoader.cs:14,67`, `Tools/NpcScheduleSimulator/ExecutionTests.cs:181`, `S/097-npc-activity-collect-water/spec.md:66` e `contracts/activity-content-contract.md` | FR-003, receita e teste da 097 colocam o balde antes da aproximação. O contrato auxiliar o descreve depois da ocupação. O balde segue com a execução após liberar a fonte. O simulador usa portas simuladas. | Registrar a divergência para a entrega 097. O Studio só altera o encaixe. A referência de regressão é a ordem executável aceita para a base escolhida. |
| E6 · `P/Editor/NpcScheduleEditor/NpcScheduleEditorRepository.cs:107,198`, `NpcScheduleEditorSession.cs:38,49` na mesma pasta | O editor preserva rascunho, undo/redo e fingerprint, valida com loaders e verifica o texto após substituição/reimportação com rollback. Os temporários têm nomes fixos. | Reusar o comportamento e os diagnósticos. Copiar a implementação C# para um servidor TypeScript não resolveria concorrência entre escritores. O editor continua dono das rotinas. |
| E7 · `S/096-npc-first-professional-activity/report.md:5,25,31`, `S/097-npc-activity-collect-water/evidence/PlayMode-transport-snapshot.json`, `S/097-npc-activity-collect-water/tasks.md` | A 096 registrou pesca de Ivo, vara na mão direita, saída, cancelamento e segundo NPC. A 097 tem snapshot e capturas do transporte, alterações em cena/código e tarefas ainda abertas na lista. | Balde é a primeira escolha. A vara oferece referência já documentada se a base disponível mudar. Nenhuma dessas evidências mede o trajeto pelo navegador. |
| E8 · `Tools/MysteryWeb/README.md`, `Tools/MysteryWeb/src/`, `Tools/MCP/README.md`, `docs/codex-token-optimization.md:17,52` | Há ferramenta web estática com JSON e validação, ponte stdio para Unity e histórico de navegação headless. O bridge Tripo tem outra finalidade. | Há precedentes de ferramentas pequenas e testes. Não foi localizado um serviço de autoria de attachments que já forneça API, sincronização ou captura de pose para um agente. |

### Origem dos movimentos e dos direitos

A UAL de Quaternius traz CC0 no `License.txt` local e o README distingue o FBX com e sem root motion. O autor distribui a biblioteca no itch.io. A referência “Low Poly Game” do prompt 01 precisa de confirmação se designar outro produto. O catálogo deve preservar fornecedor e produto separadamente do canal de distribuição. [Publicação de Quaternius](https://quaternius.itch.io/universal-animation-library)

Há material de Kevin Iglesias em **duas raízes**. O pacote `ThirdParty/Kevin Iglesias/Human Basic Motions FREE` fornece, entre outros, idle e caminhada. A pesquisa 096 registra a importação de *Human Crafting Animations FREE* 2.2 via Asset Store em `Freyja/Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing/`, após aprovação da EULA. O registro sustenta a procedência. O direito de exportar GLB para autoria, servir derivados e usar capturas como entrada de um serviço de IA precisa de confirmação para cada asset e destino. Usar amostras próprias ou de uso confirmado para revisão por agente enquanto houver dúvida. [Pesquisa 096](../../specs/arquivo/096-npc-first-professional-activity/research.md) · [Ficha do Basic Motions](https://assetstore.unity.com/packages/3d/animations/human-basic-motions-free-154271) · [Termos da Asset Store, §3.8 e apêndice §2.2.1.1](https://unity.com/legal/as-terms)

### Capacidades documentadas

O UnityGLTF declara suporte a Unity 6 e Built-in, e exportação de Animator no Editor com bake de Humanoid no rig alvo. Pode nomear clips pelos estados e incorporar a velocidade da Motion. Isso justifica testá-lo primeiro com versão fixada. O glTF define metros, sistema destro, transformações locais e quaternions XYZW. Three.js fornece amostragem temporal do mixer. A documentação sustenta a escolha dos candidatos. Nenhuma delas demonstra fidelidade no Ivo. [UnityGLTF](https://github.com/KhronosGroup/UnityGLTF#animation-export) · [glTF 2.0, §§3.4–3.5](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html) · [Three.js AnimationMixer](https://threejs.org/docs/pages/AnimationMixer.html)

A matriz de recursos do glTFast não documenta a exportação via Mecanim. Pode servir a um experimento de exportação geométrica após bake controlado, desde que o caminho preserve a pele, a hierarquia e as curvas validadas. [Matriz glTFast](https://github.com/atteneder/glTFast/blob/main/Documentation~/features.md#features)

A API de Editor fornece GUID e identificador local de 64 bits. O Playwright fornece captura de página/elemento. Entregar uma imagem de uma revisão e de um frame específicos a um cliente de agente continua sendo um aceite próprio. [Unity 6000.3, identidade de subasset](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AssetDatabase.TryGetGUIDAndLocalFileIdentifier.html) · [Playwright, capturas](https://playwright.dev/docs/screenshots)

## Pareceres independentes

Os identificadores esperados eram `architecture_reviewer`, `unity_graphics_reviewer`, `frontend_ux_reviewer` e `pragmatic_reviewer`. Não foram localizados como perfis nas configurações examinadas. O projeto contém `game-designer`, `implementer` e `validator`. A organização aprovada no anexo foi reproduzida com quatro subagentes reais, sem histórico herdado, cada um recebendo o mesmo briefing, seus quesitos e acesso aos originais. A sessão teve uma vaga além do coordenador. Os pareceres foram produzidos em sequência e sem acesso aos resultados anteriores. A interrupção da sessão ocorreu durante a rodada de frontend, cujo parecer foi recuperado na retomada.

### Arquitetura · `/root/architecture_reviewer`

**Veredito.** A direção API-first é adequada se o contrato nascer do primeiro encaixe real que volta ao jogo.

1. **A1 · Bloqueador · 01/03/06 · E3–E4.** GUID + número JavaScript pode corromper file IDs antes da importação. Usar string decimal com sinal e par GUID/local ID. Uma chave opaca também funcionaria se o manifesto resolvesse o par integral. Provar com o balde, o idle negativo e walk/run de GUIDs distintos após mover o asset com `.meta`.
2. **A2 · Bloqueador · 05/06 · E4–E5.** Definir um JSON canônico com projeção Unity, revisão aplicada e aviso de edição manual. O contrato inicial pode aplicar somente TRS aos campos do balde na mão existente. Validar dry-run, reimportação sem diff, rollback, pesca intacta e limpeza. Registrar a diferença entre o contrato antigo da 097 e sua receita executável.
3. **A3 · Alto · 02/05–07 · E6.** Um escritor controlado com revisão por conteúdo, temporário exclusivo e substituição no mesmo volume protege a atualização. Vários escritores exigiriam um protocolo adicional. Testar duas escritas na mesma revisão, IDs independentes, edição externa antes do save e reinício no meio da operação.
4. **A4 · Alto · 02/04/05/07 · E6/E8.** Serviço local comum à UI e ao cliente, mesmo preview para captura e adaptador MCP fino. Um único processo TypeScript pode servir ambos. Testar igualdade de documentos/diagnósticos e o ciclo em que agente corrige, humano reabre e Unity aplica.
5. **A5 · Médio · 02/03/05/07 · E8.** Começar com verificação condicional de revisão por foco e polling. Justificar SSE ou WebSocket por medição. Limitar raízes, origem e destinos dos assets. Usar fixture com direitos confirmados enquanto o fornecedor permanecer pendente. Medir atualização e recuperação após desconexão.

**Sequência.** 01 com amostra de catálogo e ida/volta, depois documento/API/preview, aplicação no jogo, expansão e MCP. Em aberto ficam exportador, direitos, rig, performance, cliente do agente e base final da 097.

### Unity e computação gráfica · `/root/unity_graphics_reviewer`

**Veredito.** O material local sustenta preparar a prova. A fidelidade Unity–Three.js ainda precisa ser demonstrada.

1. **U1 · Bloqueador · 01/03/07 · E2–E4/E7.** Ivo, balde, `Armature|PickUp_Table` e `HumanF@Fishing01 - Loop` dão uma amostra pequena com origem rastreável. Confirmar “Low Poly Game”, licença por destino e IDs. Caso um fornecedor fique pendente, medir o material autorizado e registrar a cobertura faltante.
2. **U2 · Bloqueador · 01/03/04 · E1–E3.** Testar UnityGLTF fixado sobre cópia de Ivo, estados isolados, velocidade 1 e root motion desligado. Se falhar, amostrar o Animator avaliado em TRS por nó. Medir duração, deformação, posição da mão e trajetória da raiz. Outro Avatar, IK ou constraints exigem prova própria.
3. **U3 · Alto · 01/04–06 · E4.** Comparar espaço físico da alça e orientação, além de TRS local. Preservar pivô, hierarquia, escala ancestral e matriz do pai. Testar rotação composta, marcadores assimétricos, osso ambíguo e transformações fora do suporte. A conversão tem inversa definida.
4. **U4 · Alto · 02/05/06 · E4–E5.** Importar apenas campos exclusivos do balde, com binding de osso por atividade se a troca de mão for requerida. Preservar ownership após liberar a fonte. Validar idempotência, rejeição sem alteração parcial, execução, cancelamento e pesca.
5. **U5 · Alto · 01/04/06/07 · E7–E8.** Medir antes da exportação, no browser e após edição/importação, inclusive entre amostras. Proposta inicial 5 mm / 1° / 1%, a calibrar pela pega. Capturar a mesma câmera/pose e confirmar abertura da imagem no cliente real. Usar marcadores sobre a captura se iluminação e materiais dificultarem o diagnóstico.

**Sequência.** Prova com ida/volta e evidências, API e perfil real, aplicação no jogo, captura para agente e expansão conforme necessidade. Direitos, desempenho, bake e observação no cliente real ficam em aberto.

### Frontend e UX · `/root/frontend_ux_reviewer`

**Veredito.** A primeira interface deve levar do exemplo de Ivo a um encaixe reconhecível no jogo e permitir revisar a alteração do agente sem perder o trabalho humano.

1. **F1 · Alto · 05 · E4–E5.** A interface deve oferecer os encaixes que o executor suporta. Uma mão compatível, um prop e visibilidade da ação bastam no primeiro ciclo. Permitir inspecionar a hierarquia e explicar a indisponibilidade de outros nós. Testar transporte e o outro prop no Unity.
2. **F2 · Alto · 01/04/05 · E4.** Campos precisos, unidade explícita, gizmo local, pausa em instante exato, enquadrar a mão e reset com undo. Duas casas decimais apagariam o offset de Ivo. Se um modo world for necessário, converter para o mesmo espaço local. Validar ajuste, undo/refazer, save/reabertura e comparação em vários frames.
3. **F3 · Médio · 03–05 · E3/E5.** Uma tela com exemplo pré-selecionado, busca pequena, hierarquia, câmera, player e inspetor. Compartilhar viewport com captura. Adiar biblioteca separada e picking 3D. Observar uma pessoa concluir sem instrução, também por teclado, com foco visível, erros textuais e rascunho preservado após troca/redimensionamento.
4. **F4 · Alto · 02/05/07 · E6.** Diferenciar “salvo” de “aplicado”, manter rascunho ao chegar revisão nova e oferecer diff por campo. Consulta por foco/polling basta como primeira alternativa. Validar conflito em um ID, reaplicação humana e sucesso em IDs diferentes.
5. **F5 · Bloqueador do aceite por agente · 07 · E7–E8.** Antecipar captura de detalhe e de contexto, fixada à pose e revisão. Navegador visível pode servir como fallback de captura se headless divergir. O teste exige que o cliente veja a imagem, identifique um erro deliberado e inspecione a correção.

**Sequência.** Prova e captura, amostra de catálogo/player, primeira edição humana e API, importação no jogo, cliente MCP, expansão. Legibilidade, desempenho, referências visuais e acesso do agente seguem abertos.

### Pragmatismo · `/root/pragmatic_reviewer`

**Veredito.** Aprovar a prova e aproximar importação, autoria humana e API. Medir o custo do Studio em produção antes de ampliar infraestrutura.

1. **P1 · Bloqueador · 01 · E1–E4.** Usar o rig e o prop reais com offset assimétrico. Medir escopo, root motion, posição, orientação e escala. Se export direto falhar, amostrar poses aplicadas ao Avatar. Cobertura de um fornecedor só deve ser declarada parcial e submetida à avaliação.
2. **P2 · Alto · 05/06 · E4–E5/E7.** Antecipar dry-run e aplicação idempotente por ID. Um ScriptableObject dedicado passa a fazer sentido com reuso comprovado entre NPCs. Comparar quaternion efetivo depois de projetar nos campos Euler. Verificar falha parcial, cancelamento, limpeza e regressão da pesca no jogo.
3. **P3 · Alto · 02/05 · E6.** Começar com um processo local e documento real. Reusar o padrão de fingerprint e rollback do Schedule Editor. Adotar ETag e reconsulta antes de eventos. Verificar concorrência UI/API, reinício, contenção de caminhos e rascunho.
4. **P4 · Médio · 03–05 · E3/E6.** Manifesto seletivo e um editor utilizável entregam busca, player, hierarquia, gizmo local e campos precisos. Ampliar após observar volume ou demanda. Testar identidade após mover o asset, troca de clip e revisão do documento vindo pela API. Comparar esforço do Studio com o fluxo atual do Unity.
5. **P5 · Alto · 07 · E8.** Quando houver preview, experimentar acesso à API e à captura pelo cliente real. Navegador e arquivo local podem fornecer a primeira evidência. Usar payloads pequenos e duas ou três imagens por revisão para limitar custo de contexto. Fechar MCP em ciclo real com antes/depois e conflito de revisão.

**Sequência.** Prova com acesso antecipado, vertical humana/API no jogo, autoria MCP e expansão sob demanda. Ficam abertos direitos, resultado do bake, latência/custo do preview e alcance do cliente.

## Matriz de achados e decisões

As linhas agrupam recomendações sobre o mesmo problema. “Aceito” indica adoção no roadmap. As medições são futuras.

| Achados | Decisão | Evidência, impacto e verificação |
|---|---|---|
| A1 · ID de 64 bits | **Aceito** | E3–E4 demonstram risco real de perda de identidade no JSON. String decimal assinada preserva o ID e distingue GUIDs. R1 verifica ida/volta. R4 verifica mover/reexportar. |
| U1 · P1 · amostra e fornecedores | **Pendente** | E2–E4/E7 sustentam os candidatos, mas “Low Poly Game” e direitos por destino precisam de confirmação. R1 registra cobertura por pacote e bloqueio explícito se faltar uma amostra. |
| U2–U3 · bake, escala, pivô e base | **Aceito** | E1–E4 sustentam começar pelo export de Animator e medir no Avatar real. O bake controlado é alternativa. R1 verifica pose, alça, trajetória e TRS. |
| U5 · tolerâncias | **Aceito como proposta** | Os limites dão um critério inicial para a pega. R1 verifica se fazem sentido para as dimensões e a câmera antes de medir. |
| A2 · U4 · F1 · P2 · aplicação e escopo do executor | **Aceito** | E4–E5 permitem encaixe único, mão suportada e uso do ciclo de vida atual. A projeção do JSON isola o balde. R2 verifica a revisão aplicada, regressão da pesca, saldo de props e idempotência. |
| F1 · múltiplos props e eventos arbitrários na primeira versão de 05 | **Rejeitado para a vertical** | O dicionário em E4 aceita uma instância por execução. As receitas de E5 já determinam equipar/desequipar. Uma retomada demanda requisito de produção e contrato de runtime. |
| A3 · A4 · P3 · serviço, persistência e paridade | **Aceito** | E6 demonstra padrão local reaproveitável. O conjunto de serviço HTTP, CLI e UI testa o mesmo contrato. R2 mede exclusão condicional e reinício. R3 testa paridade e recuperação do rascunho. |
| A5 · F4 · P3 · sincronização | **Aceito** | E6 oferece referência para conflito e reconciliação. Polling condicional em R3 precede push. R3 mede prazo observado, desconexão e alterações simultâneas. |
| A4–A5 · P3 · plataforma do prompt 02 | **Adiado** | NestJS, Compose, SSE e WebSocket têm gatilhos próprios de demanda, frequência ou reprodução. R2 demonstra abertura local por um comando e acessos limitados com a amostra real. |
| F2–F3 · P4 · escopo de interface e catálogo | **Aceito** | O TRS de E4 motiva precisão e espaço local. R3 testa bancada única, teclado e erro recuperável. R4 mede valor do uso com outra peça. |
| F2–F3 · P4 · expansão | **Adiado** | Gizmo world, picking 3D, busca global, paginação e histórico avançado ficam sujeitos à observação de uso. R4 mantém o segundo encaixe como prova de reuso, com escopo limitado. |
| A4 · U5 · F5 · P5 · captura e cliente real | **Aceito** | E8 sustenta explorar cedo artefatos de imagem e stdio. R1 tem sonda de visualização, R3 fixa captura ao mesmo renderer e R5 exige inspeção e edição pelo MCP. A compatibilidade do cliente continua pendente. |

### Divergências e escolha do coordenador

- **Ordem da primeira entrega.** Frontend propôs antecipar a edição básica antes de aplicar a configuração. Pragmatismo juntou edição e importação numa única entrega. O roadmap usa dois aceites próximos. R2 fecha API → Unity com o documento real. R3 coloca a UI sobre a mesma operação. Isso expõe cedo o efeito no binding compartilhado e limita o custo de mudar o contrato.
- **Segunda peça.** O revisor pragmático condicionou outro prop ao uso observado. O prompt 05 prevê uma segunda demonstração. R4 conserva esse aceite após a vertical e permite avançar R5 em paralelo. O segundo clip continua obrigatório para a cobertura de fornecedores em R1, sujeito à disponibilidade e aos direitos.
- **Mão selecionável.** Frontend propôs mostrar a hierarquia e identificar os destinos compatíveis. Unity demonstrou que escrever no campo compartilhado muda a pesca. A vertical permite autoria na mão direita. A hierarquia pode explicar as outras opções. A expansão para outro osso depende de um binding com efeito isolado.
- **Quando experimentar a automação visual.** Frontend e pragmatismo antecipam a verificação do acesso. O roadmap verifica o caminho da imagem em R1, as operações no cliente que chamará a API em R2, captura reproduzível em R3 e o fluxo MCP em R5. Assim, cada falha tem um componente identificável.
- **Propriedade do dado.** A recomendação de JSON canônico vale para o encaixe. Prefab, Avatar e clip preservam autoridade no Unity. Atividade, agenda e momento de equipar seguem nos contratos do jogo. Os campos Unity gerados são aplicados com diff explícito e revisão rastreável.

### Pendências e condições de avanço

**Confirmado em arquivos.** Identidade de subassets, bindings do controller, limites do executor, configuração local do balde, precedentes de autoria e estado da 097. O relatório da 096 e as evidências locais da 097 são registros históricos.

**Provisório.** UnityGLTF com versão fixada, representação Unity-local, API HTTP/TypeScript em um processo, React a avaliar, polling condicional e stdio para o adaptador MCP. O roadmap explicita alternativas e gatilhos.

**Experimentos obrigatórios.** R1 mede bake, fidelidade, pivô e reversibilidade e verifica direito de uso por origem. R2 comprova importação, coexistência com a pesca, limpeza e escrita condicional. R3 comprova usabilidade e captura reproduzível. R4 mede custo com uma segunda peça. R5 confirma acesso real do agente à escrita e à imagem. Licença, falta de representação estável, erro de pose ou ausência do cliente de imagem bloqueiam os aceites correspondentes. [Condições de avanço no roadmap](FREYJA_STUDIO_ROADMAP.md#primeira-feature-a-especificar-após-aprovação)

## Originais e rastreabilidade

Pré-análise em `.codex-attachments/de9ea550-6eb3-4e37-8ff9-26e3d8dbc600/4f5b2892-8306-4043-aec0-89a2a44637fc/00-pre-analise-roadmap-freyja-studio.md`. ZIP recebido em `.codex-attachments/7cce48a8-84ef-479f-be37-59c7458b0c28/cda58fb2-bfc9-4bef-897e-5812b391c1b2/freyja-studio-prompts_1_.zip`, SHA-256 `10a3628435eb062adcebf953fca0e72cea72b57b890f11d6dae4000ee89a9902`. Conferidos o README `00-LEIA-ME.md` e os sete originais na ordem do [mapa de etapas](FREYJA_STUDIO_ROADMAP.md#correspondência-com-o-zip). A extração ocorreu fora do repositório. O ZIP permanece no caminho original.
