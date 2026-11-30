# Validação manual

Pré-requisitos: Unity 6000.3.25f1 com projeto `Freyja/` aberto em Edit Mode; Freyja Studio local aberto com o Compose documentado em `Tools/FreyjaStudioProof/README.md`; fixture com duas pastas de animações e duas de props, incluindo subpastas e nomes duplicados.

## Seleção de pastas

1. No Studio, acione a escolha da pasta de animações. No diálogo do Unity, escolha a pasta de fixture dentro de `Assets`.
2. Repita para props. Confirme que caminho, GUID e itens encontrados correspondem à pasta escolhida.
3. Cancele a escolha da pasta de props e confirme que a seleção anterior continua válida.
4. Escolha uma pasta vazia e uma pasta removida; confirme mensagem acionável sem perder o rascunho.
5. Reinicie o Studio e confirme que os recursos reaparecem sem nova seleção.
6. Confira que a montagem Docker contém somente `Freyja/Library/FreyjaStudioBridge/`, não a árvore inteira do projeto.

## Pivot

1. Abra um encaixe com um prop assimétrico. Anote a posição visual, orientação, escala e transformação atual.
2. Mova o pivot e confirme que o mesh não salta ao trocar o ponto; gire e escale e confirme que a transformação ocorre ao redor do novo pivot.
3. Faça o mesmo com escala não uniforme e uma rotação em cada eixo.
4. Salve e reabra. Confirme que o ponto, a transformação e a prévia são reproduzidos.
5. Abra um documento antigo sem `localPivot`; confirme que ele é interpretado como pivot zero.
6. Aplique uma revisão em binding temporário, confira posição efetiva no Unity e Play Mode, e use Undo para restaurar.
7. Compare hash/mtime do asset fonte antes e depois; nenhuma alteração é esperada.

## Verificações automatizadas

- `npm test` em `Tools/FreyjaStudioProof/`.
- Unity recompile e EditMode tests existentes/atualizados via Unity CLI.
- `git diff --check` e conferir `.meta`/assets em `Freyja/Assets/_Project/`.

## Resultado observado nesta implementação

- Passaram 22 testes Node, `node --check app.js`, `docker compose config -q`, recompile do Unity e 23 testes EditMode de `Freyja.StudioProof.EditModeTests`.
- A seleção integrada confirmou as pastas de animações e props e seus GUIDs. Os caminhos eram fixtures; a configuração temporária foi removida após a checagem.
- O gizmo de pivot moveu o ponto e Undo o restaurou. Não foi concluído o aceite de persistência/reabertura nem de aplicação no Unity em Play Mode.
- Faltam executar os cenários de pasta vazia, cancelamento, timeout, subpastas, nomes duplicados, reinício do Studio e preservação de edição não salva. Veja `report.md` para limites e evidências completos.
