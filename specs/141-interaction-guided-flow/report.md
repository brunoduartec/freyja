# Relatório: Fluxo guiado do editor (spec 141)

**Estado**: implementada e verificada por testes automáticos (03/12/2026); **aguarda a validação visual** no Studio (Docker precisa ser reconstruído) e a aceitação da 133, de que esta branch deriva.

## Entregue
- `suggestProfileIdentity`, `editTargetOf`, `nextStepHint` (puras, em `interaction-editor-view.js`).
- Botão **"Editar este objeto"**: cria o rascunho com Id/nome sugeridos, abre o perfil existente (um) ou pede escolha (vários). Id digitado vence a sugestão e sempre cria.
- Linha **"Próximo passo"** derivada do estado; **Ctrl+S / Cmd+S** salva pelo caminho existente, inclusive com foco em campo.

## Evidência
| Verificação | Resultado |
|---|---|
| `node --test` (Tools/FreyjaStudioProof) | 476 passam, 0 falham |
| `ui-interaction-editor.check.mjs` | 47/47 |

## Linha de base (SC-003)
Antes: criar o rascunho = 4 ações (objeto, Id, nome opcional, "Criar rascunho") e 1–2 digitações; ver o personagem ≈ 7 ações; banco com 2 slots ≈ 12 (estudo `../133-…/estudo-reducao-passos.md`, estimado por leitura do código). Depois: criar = 2 ações, 0 digitações (coberto pelo check de UI). Tempo real não cronometrado.

## Limitações
- Perfis do objeto são casados por `objectDisplayPath` (único campo do resumo da lista).
- Ação sugerida, reprodução automática e slot espelhado ficam fora (spec futura).

## Plano manual curto
1. Reconstruir o Docker do Studio; abrir `/interacao`.
2. Escolher o banco sem digitar: um clique cria o rascunho com Id sugerido; a dica pede a ação.
3. Salvar com Ctrl+S (e com foco num campo); clicar de novo em "Editar este objeto": abre o perfil salvo.
4. Dois perfis do mesmo objeto: mensagem pedindo escolha na lista.
