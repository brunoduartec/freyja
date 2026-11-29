# Tarefas · Freyja Studio R1

## Fase 1 · confirmar amostra e permissões

- [x] T001 Inspecionar branch 098 e Unity Editor. Confirmado Unity 6000.3.25f1 e cena principal sem alteração; corrigido o registro: os pacotes não ficaram intactos. A branch inclui UnityGLTF 2.25.1 no manifest/lock e dependências transitivas (ShaderGraph/Searcher).
- [x] T002 [P] Comparar asset local do balde da 097, GUID e .meta com o worktree de prova. Prefab, FBX e ambos `.meta` coincidem byte a byte por SHA-256; GUID do prefab `5868d96a41fcf4f5f9b54b04aaaf5c3e`. Sem incorporar commits da 097. Uso local no destino temporário `Assets/_Project/Art/Props/StudioProof/` está autorizado nesta prova.
- [ ] T003 (PARCIAL) GUID/file ID, Avatar Humanoid, duração, loop e binding dos dois clips foram resolvidos e registrados no manifesto. A UAL traz CC0; a página oficial de Human Crafting Animations FREE lista a Standard Unity Asset Store EULA. O pacote local não traz cópia da licença/entitlement; clips usados só localmente, sem redistribuição ou envio externo.
- [x] T004 Registrar decisões e bloqueios em research.md. As permissões para uso externo ainda não estão confirmadas; a exportação foi produzida apenas como artefato local de prova e não foi compartilhada.

## Fase 2 · exportar referência

- [x] T005 [P] Fixar UnityGLTF 2.25.1 e confirmar documentação de Unity 6/Built-in. O pacote foi instalado no worktree, com dependências transitivas registradas; a exportação local dos dois clips passou.
- [x] T006 Na ferramenta de prova, exportar o Animator temporário por estado a velocidade 1, declarando root motion/loop e sem alterar fontes. Geração local 71ffd0b6998747ef88ada08f27d76e00.
- [x] T007 Gerar manifesto local com GUID/file ID como strings, generationId, rig signature, RightHand, escala, hashes e origem dos assets. Manifesto e GLBs locais correspondem à geração 71ffd0b6998747ef88ada08f27d76e00.
- [ ] T008 (PARCIAL) Instanciar e amostrar Ivo, prop e dois clips em cena temporária. O relatório tem 2 clips × 5 instantes e dez renders Unity locais em `Tools/FreyjaStudioProof/previews/captures/`; pontos são centros inferior/superior da AABB, não landmarks da alça. Capturas do browser com câmera correspondente ainda faltam.
- [x] T009 N/A: exportação direta do Animator com UnityGLTF 2.25.1 passou; não foi necessário bake alternativo.

## Fase 3 · viewer, ajuste e retorno

- [x] T010 Criar a página Three.js local, GLTFLoader, playback, pausa, loop, scrub e amostragem numérica. Corrigido o scrub: a action pausada agora avalia o timestamp antes de voltar a pausar. No browser, a pose muda ao scrubbear PickUp_Table em 0,247 s e Fishing01 em 0,664 s.
- [x] T011 Anexar o prop à mão pelo RightHand único do manifesto e converter TRS Unity para glTF na prévia; preservar os valores Unity no documento. A conversão para esta geração reflete X em posição/quaternion e coincide com os transforms Unity reportados. Candidato visual de escala 0,015 ficou visível em Fishing01 no início/pico e PickUp_Table no pico em vista lateral; inspeção de pega detalhada segue aberta.
- [x] T012 Implementar campos precisos de TRS, reset e persistência local com IDs textuais. Escala tornou-se editável para esta calibração. A revisão local `99b7ab8b-691d-4eaa-a860-1b643331bbcc` com escala 0,015 e Euler (-90,0,0) foi salva e reaberta com os mesmos valores.
- [x] T013 Implementar aplicador do documento somente na PreviewScene descartável, validando as referências antes de aplicar. Aplicou o TRS salvo e mediu a instância no Unity.
- [x] T014 Comparar os cinco instantes dos dois clips. `data/browser-comparison.json` usa o candidato visual atual: posição (0; -0,0007; 0), Euler (-90; 0; 0), escala (0,015; 0,015; 0,015). O Unity report foi regenerado via CLI às `2026-11-29T00:13:23Z`; a comparação browser salva às `00:02:42Z` tem mesma geração, TRS e dez chaves clip/instante que o report regenerado. Não foi reexecutada a UI depois da regeneração. Máximos nos dez pares: mão 1,816 mm/0,2973°, prop 1,671 mm/0,2973°, escala relativa 0,0001602% e AABB 2,495 mm, dentro das tolerâncias de 5 mm/1°/1%. Os maiores deltas residuais são em amostras de PickUp_Table; causa exata da interpolação residual em aberto. A comparação numérica não é screenshot pareada e AABB não identifica a alça; CS-02 permanece parcial.

## Fase 4 · evidência e decisão

- [ ] T015 (PARCIAL) Capturar vistas pareadas. Há dez renders Unity nos mesmos tempos do relatório, inspeção local do viewer em Fishing01 (0,668 s) e uma captura da Scene View com as duas poses de pico. Falta salvar imagens do browser nos mesmos dez tempos/câmeras e detalhe pareado da pega.
- [x] T016 Inspecionar as capturas localmente no Unity e no browser. Nenhuma imagem de pesca foi enviada a serviço externo de análise.
- [ ] T017 (PARCIAL) Métricas Unity e comparação numérica browser↔Unity do candidato 0,015 nos dez pares estão abaixo das tolerâncias após corrigir a base, inclusive escala (delta máximo 0,0001602%). O relatório inclui renders Unity locais para os dez tempos; a comparação browser será regenerada após o último relatório para atualizar a referência. Geração, valores de referência e timestamps coincidem; TRS coincidem dentro da precisão de serialização (diferença máxima de rotação `1,22 × 10⁻⁸`). AABB não fornece landmarks da alça; CS-02 continua parcial.
- [x] T018 Atualizar relatório, comparação local e guia com comandos, arquivos, máximos observados e limitações. O candidato 0,015 foi aplicado e medido em PreviewScene descartável. A cena principal e FBXs fonte não foram alterados; há alterações de pacote documentadas em T001.
- [ ] T019 (PARCIAL) Execução via `script run` passou no Editor gráfico e gerou relatório/capturas; console ground truth atual: 0 erros de compilação, 1 warning de Account API. O menu interativo ainda não foi validado: a tentativa anterior via MCP registrou Assert no `DisplayDialog` final. A página e o applier usam a mesma revisão de TRS, mas faltam capturas pareadas.

## Dependências e estratégia

- T001–T004 precedem a exportação e a aplicação do prop. Direito ou acesso ausente exige pausar a amostra afetada.
- T005–T008 formam o primeiro portão técnico. T009 é alternativa única antes de decidir go/no-go.
- T010–T012 dependem de ao menos um GLB e mapa válidos. T013 depende do contrato persistido.
- T014 concluiu a comparação numérica do candidato visual de escala 0,015 nos dez pares, após corrigir o eixo de conversão. T015–T019 seguem dependendo de evidência visual pareada e landmarks reais da alça. Evidência de cada fornecedor é relatada separadamente.
- Não paralelizar Unity Editor, alteração de assets importados e compilação.
