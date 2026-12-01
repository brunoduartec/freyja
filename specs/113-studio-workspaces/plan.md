# Implementation Plan: Áreas separadas para encaixe de prop e composição de ações

**Branch**: `113-studio-workspaces` | **Date**: 2026-11-30 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/113-studio-workspaces/spec.md`

## Summary

Dividir a interface do Freyja Studio em três áreas por abas: Biblioteca, Encaixe do prop e Ação. A prévia 3D, a linha do tempo, o cabeçalho e os diálogos continuam compartilhados.

A abordagem ([research.md](research.md) R1):
- marcar os blocos existentes com `data-workspace`;
- alternar a visibilidade por um único controlador;
- manter todos os `id`s, a API e o comportamento de salvar, aplicar e exportar.

Somam-se a isso:
- a persistência da área no `#hash` + `localStorage` (R2);
- o marcador de "não salvo" por aba, com novo rastreio de alterações da ação (R3);
- o retorno da prévia ao sair da Ação (R4);
- os atalhos da Biblioteca para Encaixe e Ação (R6).

## Technical Context

**Language/Version**: JavaScript ES modules (navegador + Node ≥ 20), HTML/CSS
**Primary Dependencies**: three 0.181.2 (prévia, sem mudança), playwright-core 1.65.1 (script de verificação)
**Storage**: `location.hash` e `localStorage` (`freyja-studio-workspace`), só no navegador
**Testing**: `npm test` (`node --test`) com o novo `workspace-state.test.mjs`; `ui-workspaces.check.mjs` contra um Studio em execução; validação manual pelo [quickstart.md](quickstart.md)
**Target Platform**: Studio local (Docker em `127.0.0.1:18009` ou `npm start`)
**Project Type**: ferramenta web de autoria (UI + servidor local)
**Performance Goals**: troca de área instantânea (< 100 ms), sem recarregar a prévia, exceto ao restaurar após uma sequência
**Constraints**:
- sem mudanças na API nem no Unity;
- sem renomear `id`s;
- acessibilidade das abas no padrão WAI-ARIA;
- funcionar em largura ≤ 900 px.

**Scale/Scope**: `index.html`, `styles.css`, `app.js`, o novo `workspace-state.js` (+ teste), o novo `ui-workspaces.check.mjs` e o README

## Constitution Check

| Princípio | Situação |
|---|---|
| 1. Entrega verificável; propostas identificadas | ✅ Spec aprovada; a área padrão e o local da amostra estão registrados como suposições |
| 2. Unity via MCP para jogo | N/A: a mudança é só na ferramenta web; o Unity não é tocado |
| 3. Direção visual do jogo | N/A |
| 4. Narrativa/pistas | N/A |
| 5. Tarefa aponta para evidência | ✅ tasks.md cita os arquivos; report.md recebe a saída do script e as capturas |

**Pós-design**: sem violações.

## Project Structure

### Documentation (this feature)

```text
specs/113-studio-workspaces/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/workspace-ui.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code

```text
Tools/FreyjaStudioProof/
├── index.html                 # abas, data-workspace nos blocos, h1#workspaceTitle, avisos .workspace-empty, botão #composeWithProfile
├── styles.css                 # barra de abas, layout por área, marcador de não salvo, ≤ 900 px
├── app.js                     # controlador de área, snapshot da ação, atalhos, integração com a restauração da prévia
├── workspace-state.js         # novo: resolveWorkspace, isActionDirty, canonicalAction (puro)
├── workspace-state.test.mjs   # novo
├── ui-workspaces.check.mjs    # novo: verificação Playwright contra o Studio em execução
├── server.mjs                 # incluir workspace-state.js nos arquivos estáticos
└── README.md
```

**Structure Decision**: manter a página única e o `app.js` atual. A lógica nova e testável vai para um módulo puro, seguindo o padrão de `source-library-state.js`.

## Fases

1. **Fundação**:
   - `workspace-state.js` + testes;
   - marcação `data-workspace`, barra de abas e o controlador `setWorkspace`, com hash e `localStorage`;
   - CSS de visibilidade e layout.
2. **US1**:
   - cada área mostra só os seus blocos;
   - título por área;
   - teclado nas abas;
   - persistência e padrão inicial.
3. **US2**:
   - snapshot da ação;
   - marcadores de não salvo;
   - restauração da prévia ao sair da Ação;
   - diálogo de credencial mantendo a área.
4. **US3**:
   - atalhos "Encaixar prop nesta combinação" e "Compor ação com este modelo";
   - avisos com "Ir para a Biblioteca".
5. **Polimento**:
   - script Playwright;
   - README;
   - validação no Docker;
   - report.

## Riscos

- **Bloco órfão sem `data-workspace`** aparecer em todas as áreas → o script de verificação lista os blocos visíveis por área (SC-001).
- **`confirmLeave` e fluxos que fecham `#sourcePanel`** → revisar os pontos que dependem de `sourcePanel.open`, já que a Biblioteca deixa de ser um `<details>` recolhível dentro do Encaixe.
- **Snapshot da ação divergente do servidor** (o servidor normaliza campos) → o snapshot é tirado da resposta do servidor ao salvar e ao abrir.

## Complexity Tracking

Sem violações.
