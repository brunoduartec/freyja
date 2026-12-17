# Orientações para agentes — Freyja

Freyja é um jogo 3D de investigação narrativa, low poly com pixels visíveis nas silhuetas. Consulte só os trechos pertinentes de `GDD.md`, `.specify/memory/constitution.md` e da spec ativa. Distinga fatos observados, depoimentos, hipóteses e propostas. Registre divergências e preserve as decisões aprovadas.

## Notas de progresso

- No início da sessão, leia `NOTES.md` antes de explorar o código.
- Ao terminar uma tarefa, atualize-o em 2-3 linhas. Substitua o que ficou velho e mantenha o arquivo em até 40 linhas.

## Quando usar o Spec Kit

- Fluxo completo (specify → plan → tasks → implement) só para features novas grandes, que envolvam vários sistemas ou mais de ~3 arquivos.
- Bugs, ajustes de valores, refatorações pequenas e mudanças que cabem em 2-3 frases: implemente direto, sem pasta nem branch de spec.
- Clarify, checklist e analyze só quando o usuário pedir. Isso inclui o `checklists/requirements.md` que o `speckit-specify` gera sozinho.
- Specs têm no máximo uma página, sem seções vazias ou de template.
- Na dúvida, pergunte "Spec completa ou direto?".

## Fluxo com spec

- Trabalhe em iterações curtas e avaliáveis. Apresente a spec e aguarde aprovação explícita antes de planejar, gerar tarefas ou implementar. “Pode seguir”, após avaliar a entrega anterior, autoriza preparar a próxima spec. Ao concluir a entrega, aguarde nova avaliação.
- Verifique Git e branches locais/remotas antes de uma nova spec. Prefira `main` atualizada quando for possível preservar o trabalho em andamento. Rode `.specify/scripts/bash/create-new-feature.sh --dry-run --json --short-name <nome-curto> "<descrição>"`, crie ou selecione a branch sequencial retornada e repita o comando sem `--dry-run`. Confirme a correspondência da branch, da pasta em `specs/` e de `.specify/feature.json`. Retome specs existentes na branch correspondente. Preserve o histórico e as mudanças de outras entregas.
- Leia `spec.md`, `plan.md` e `tasks.md` aplicáveis. Atualize tarefas concluídas com evidência e indique arquivos, verificações e limitações ao entregar. Salve as entregas na raiz deste repositório.
- Sempre que uma spec for concluída e validada, integre a branch da entrega à `main` antes de encerrar a tarefa. Verifique o resultado da integração e preserve as alterações locais de outras entregas.

## Não ler nem buscar

- `Library/`, `Temp/`, `Logs/`, `obj/`, `Build/`, `Builds/`, `UserSettings/`, `specs/arquivo/`, `*.meta`, `*.blend`, `*.unity` e `*.prefab`.
- Abra cenas e prefabs no Editor só a pedido ou para a validação em Play Mode exigida abaixo.

## Estilo de trabalho

- Leia só os arquivos necessários. Se não souber onde algo está, pergunte em vez de varrer o projeto. O índice fica em `docs/ai/project-context.md`.
- Responda em português, com explicações curtas, a não ser que o usuário peça mais. Mostre o diff ou o trecho alterado, nunca o arquivo inteiro.
- Ordem de custo: comando local compacto, script em lote, MCP seletivo, screenshot só com requisito visual.
- Agrupe consultas ou mudanças independentes, verifique apenas o fluxo afetado e investigue a causa antes de tentar novamente. Use o log original quando for preciso diagnosticar.
- RTK: use para saídas volumosas e `rtk proxy` ou o comando nativo quando precisar do conteúdo exato. No Codex, leia `~/.codex/RTK.md` uma vez por sessão. No Claude Code, um hook já reescreve os comandos: não prefixe `rtk` à mão.
- Resolva tarefas pequenas na sessão principal. Use `implementer` para implementação delimitada, `validator` para verificação independente e `game-designer` para regras, progressão, UX ou balanceamento. Delegue um papel por vez com objetivo, arquivos relevantes, aceite e pendências, sem herdar o histórico quando possível. Feche a delegação ao receber a resposta.
- Os agentes de `.claude/agents/` espelham os de `.codex/agents/`. Opções de ferramentas e reversão: `docs/codex-token-optimization.md` e `docs/ai/token-optimization.md`.

## Unity e Blender

- A raiz Unity é `Freyja/` e a cena principal é `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. Crie outra cena somente por pedido ou necessidade técnica concreta. Respeite `ProjectVersion.txt` (6000.3.25f1), Built-in, manifesto e lock de pacotes. Atualizações de dependências exigem escopo aprovado.
- Use os MCPs do Unity e Blender quando disponíveis, sempre em objetos específicos, nunca na cena inteira. Reutilize IDs até a cena ou o import mudar. Para ativar a integração ou confirmar projeto e cena, consulte `Tools/MCP/README.md`. Se o MCP falhar, indique a limitação e prossiga por CLI ou arquivos no escopo possível. Reserve a afirmação de validação no Editor para checagens executadas nele.
- No Blender, prefira scripts bpy em lote com retorno curto e evite screenshots.
- Mantenha conteúdo próprio em `Assets/_Project/`, conteúdo de terceiros separado e fontes editáveis em `Source/Blender/`. Versione assets com seus `.meta`, `Packages/` e `ProjectSettings/`, preservando GUIDs, serialização de texto e metadados visíveis. Mantenha caches, logs, builds e arquivos gerados de IDE fora do Git.
- Use as skills `freyja-unity-edit` e `unity-workflow` ao editar C#, cenas ou prefabs, e `freyja-blender-export` e `blender-workflow` no Blender. Mudanças de código exigem checar compilação e Console. Mudanças de cena ou interação exigem Play Mode. Use a câmera real quando a mudança afetar a aparência. Planeje verificações adicionais conforme o risco.
- No Tripo, use o modo padrão de geração com textura. Evite Smart Mesh pelo custo e só use esse modo se o usuário pedir explicitamente. Confira visualmente cada imagem recortada, com o objeto inteiro e isolado, antes do envio. Se a topologia solicitada exigir uma etapa separada de texturização, inclua essa etapa e seu custo no plano antes de gerar. Verifique a textura aplicada e a contagem de faces antes da entrega.
- Ao concluir qualquer geração no Tripo, informe os créditos efetivamente cobrados, incluindo tentativas cobradas, e o saldo disponível consultado na conta.
