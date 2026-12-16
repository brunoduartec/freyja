# Contrato de interface: áreas do Studio

O contrato é verificado por `Tools/FreyjaStudioProof/ui-workspaces.check.mjs`.

## Abas

- `<div role="tablist" aria-label="Área do Studio" class="workspace-tabs">` fica logo abaixo do `<header>`.
- Há três `<button role="tab">` com `id` `tabLibrary`, `tabAttachment` e `tabAction`. Cada um tem `aria-controls`, `aria-selected` e `data-workspace`.
- Teclado: as setas ←/→ movem o foco entre as abas, Enter/Espaço ativa, Home/End vão às pontas (padrão WAI-ARIA tabs).
- Cada aba pode ter `<span class="unsaved-dot" hidden>` com o texto acessível "não salvo".

## Painéis

- `main[data-active-workspace="library|attachment|action"]`.
- Todo bloco com `data-workspace` diferente da área ativa fica `hidden`.
- Cada área tem um painel `role="tabpanel"` com `aria-labelledby` apontando para a aba.
- Blocos sem `data-workspace` estão sempre visíveis: o header, a prévia (`section.preview`), a linha do tempo, `#error` e os diálogos.

## Navegação

- `location.hash` ∈ {`#biblioteca`, `#encaixe`, `#acao`} define a área. O evento `hashchange` troca a área sem recarregar.
- O título `h1#workspaceTitle` muda com a área.

## Atalhos

- Biblioteca:
  - `#useSourcePair`, com o texto "Encaixar prop nesta combinação", ativa `attachment` depois de carregar;
  - `#composeWithProfile` ("Compor ação com este modelo") ativa `action` e filtra `#actionClip` pelo perfil.
- Encaixe e Ação: `.workspace-empty` com o botão "Ir para a Biblioteca" aparece quando a área não tem recurso pronto.

## Sem mudanças

Rotas da API, payloads, ETags e o comportamento de salvar, aplicar e exportar permanecem iguais.
