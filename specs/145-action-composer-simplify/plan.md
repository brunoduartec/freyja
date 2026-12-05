# Plano: Simplificar a aba Ação do Studio (spec 145)

**Branch**: `145-action-composer-simplify` (derivada da 143) · **Spec**: [spec.md](spec.md)

## Abordagem

Só front-end do Studio (`Tools/FreyjaStudioProof/`: `index.html`, `styles.css`, `app.js`, mais um módulo puro novo). Sem mudança em API, MCP, schema, Unity, timeline ou preview. **Todos os IDs existentes são mantidos** (FR-009): elementos são reagrupados e escondidos, não renomeados nem removidos, exceto os de confirmação de versão (`gotoUpgradeNotice/Confirm/Cancel`, `propV7Confirm/ConfirmBtn/CancelBtn`, `convertActionV5`), que saem junto dos seus testes.

## Estrutura nova de `#panelAction`

```
#actionHeader      nome · seletor "Nova ação · Abrir…" (contém #actionLibrary*, #actionAdvanced)
#actionSequence    #sequenceSegments · resumo em uma linha (duração, segmento, prop)
  #addMenu         botão "+ Adicionar" → Clip | Template | Ir até   (um painel aberto por vez)
    #addPanelClip      (#actionClipPicker, #actionClip, #addActionClip)
    #addPanelTemplate  (#actionTemplateFieldset e filhos)
    #addPanelGoto      (#actionGotoFieldset e filhos, sem os avisos de versão)
#groupProps        <details>  "Props e eventos" · resumo · "Ajuste fino" (encaixe local) aninhado
#groupRepeat       <details>  "Repetição" (#actionLifecycle: modo, iterações, prazo)
#actionFooter      sticky: Salvar ação · Voltar ao preview atual · #actionComposerStatus · versão
```
"Janela do preview", "Pedir término" e "Simular cancelamento" passam para `.timeline-toolbar` (`#actionTimeline`); IDs e handlers iguais.

## Decisões

- **Estado de UI puro** (`action-panel-state.js`, novo, testado em Node): `nextAddPanel(current, choice)` (um aberto por vez; Esc/escolha repetida fecha), `groupSummary(draft)` (resumos de uma linha de props/eventos e repetição), `groupsWithErrors(draft, validation)` (quais grupos abrir ao salvar), `addOptionAvailability(draft, templates)` (habilitada + razão em texto, p/ Ir até e Template). `app.js` só liga isso aos elementos; nada é persistido no documento.
- **Menu Adicionar**: `button#addMenuButton[aria-expanded][aria-controls]` + três botões de opção; os painéis são os `fieldset` atuais movidos, com `hidden` controlado pelo estado. Foco volta ao botão ao fechar; Esc fecha.
- **Grupos**: `<details>` nativo (acessível, `aria-expanded` implícito) com `<summary>` mostrando título + resumo. "Salvar" com erro abre o grupo apontado por `groupsWithErrors` e foca o primeiro campo inválido.
- **Rodapé fixo**: `position: sticky; bottom: 0` dentro da `aside`, com `padding-bottom` no conteúdo para não cobrir o último campo (≤ 1100 px também).
- **Versão automática e monotônica** (FR-007): `insertGoto` chama `applyGotoInsertion` direto (hoje, em v5, guarda `state.pendingGoto` e espera confirmação); `addActionTemplate` ignora a trava `needsV7Upgrade` e segue; `convertDraftToV5` passa a ser chamado sozinho quando o autor abre "Velocidade e trecho" de um segmento de ação com ciclo de vida em v4 (a disclosure por segmento aparece para qualquer ação com ciclo de vida). Cada elevação reaproveita as funções puras existentes (`applyGotoInsertion`, `applyTemplateToDraft`, `convertDraftToV5`); nenhuma versão baixa. Texto "v6/v7" some da UI; a versão do documento aparece só no rodapé. `state.pendingGoto` e os estados de confirmação saem.
- **Ajuda**: cada `p.hint` de bloco fica com ≤ 1 linha; o texto longo vai para `title` do cabeçalho do grupo.
- **Compatibilidade de testes**: `ui-*.check.mjs` que clicam em campos agora dentro de grupos/menus ganham um passo de expansão (helper `openGroup(page, id)` / `openAdd(page, "goto")`); asserções de documento salvo não mudam (SC-003). Os checks de confirmação (`ui-action-goto`, parte de `ui-action-multiprop`) passam a afirmar a ausência da confirmação e a elevação direta.

## Riscos

- Mover `fieldset`s que `app.js` habilita/desabilita (`actionGotoFieldset.disabled`) não pode alterar a lógica: só o contêiner muda.
- O app.js tem 4k linhas e handlers espalhados; mudar visibilidade em vez de remover elementos mantém `$()` sem null. Os elementos de confirmação removidos exigem varrer referências (grep por cada ID).
- Auto-elevação v4→v5 ao abrir "Velocidade e trecho" é a decisão menos óbvia; se confundir, trocar o gatilho para "ao salvar" sem tocar o resto.

## Verificação

`node --test` (baseline antes da 1ª mudança; sem regressão), `ui-action-*.check.mjs` e `ui-template-in-action.check.mjs` contra o Studio em servidor temporário, Console do navegador sem erros, captura 1300×650 inspecionada (SC-001/SC-002). Sem Unity: nada de C# muda, então não há Edit/Play Mode. Itens humanos entram no plano de testes manuais (`specs/backlog/action-composer/plano-de-testes-manuais.md`, seção 145).
