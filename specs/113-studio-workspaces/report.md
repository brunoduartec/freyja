# Relatório de validação — 113 Áreas separadas no Studio

Data: 2026-11-30 · Branch: `113-studio-workspaces`

## Linha de base (T001)

- `npm test`: **44/44** antes das mudanças.
- Captura da página antes: uma única coluna lateral empilhava Biblioteca, Action Composer, "Escolha o que ajustar", "Ajuste do objeto" e Captura. A barra Mover/Girar/Tamanho/Pivot e as alças do prop ficavam sempre visíveis.

## Testes automatizados

- `npm test`: **48/48**, com +4 testes em `workspace-state.test.mjs`:
  - resolução da área inicial;
  - detecção de recursos prontos;
  - `isActionDirty`;
  - navegação por teclado.
- `node ui-workspaces.check.mjs http://127.0.0.1:18009/` contra o Docker recriado: **24/24**. Saída:

```text
ok   área inicial resolvida — attachment
ok   SC-001 library: só controles da área — próprios 4/4, compartilhados ok
ok   hash library
ok   título library — Biblioteca do projeto
ok   SC-001 attachment: só controles da área — próprios 6/6, compartilhados ok
ok   hash attachment
ok   título attachment — Encaixe do prop
ok   SC-001 action: só controles da área — próprios 4/4, compartilhados ok
ok   hash action
ok   título action — Composição de ação
ok   teclado →
ok   teclado End
ok   teclado Home
ok   recarregar mantém a área
ok   #encaixe abre o Encaixe
ok   hashchange troca a área
ok   hash inválido cai no salvo/padrão — library
ok   SC-003 marcador e rascunho da ação — marcador true, segmentos 1
ok   US2-2 prévia volta ao encaixe ao sair da Ação — pré-visualizando true, restaurado true
ok   T015 diálogo de credencial mantém a área — diálogo aberto e cancelado na Ação
ok   US3 Compor ação com este modelo abre a Ação filtrada — clips 3
ok   US3 Encaixar prop nesta combinação abre o Encaixe
ok   ≤ 900 px: abas e prévia visíveis, sem rolagem horizontal — overflow false
ok   sem erros de JavaScript

24/24 verificações passaram
```

## Evidência visual (Docker, 1440 × 900 e 800 × 900)

- **Biblioteca:** só pastas, arquivos e preparação. O título é "Biblioteca do projeto". Sem alças do prop na prévia.
- **Encaixe do prop:** barra de manipulação, "Escolha o que ajustar" e "Ajuste do objeto". As alças aparecem na prévia.
- **Ação:** só "Sequência de clips". Sem barra de manipulação e sem alças. O status passa de "Aguardando catálogo…" para "Escolha um clip e adicione à sequência."
- **800 px:** as abas mostram os pontos de "não salvo" em Encaixe e Ação, a prévia continua visível e não há rolagem horizontal.

## Ajustes feitos durante a validação

1. As alças do posicionador continuavam visíveis na prévia fora do Encaixe. Agora `applyTransformControlsVisibility` só as exibe na área Encaixe, preservando o estado pedido pelo fluxo de encaixe.
2. A mensagem "Aguardando catálogo de animações." ficava parada depois que o catálogo carregava.
3. Os campos de texto e senha não tinham o estilo dos demais campos.

## Observação fora do escopo

Depois de "Encaixar prop nesta combinação" com as animações Quaternius preparadas, a câmera da prévia em 800 px abre muito próxima do modelo (close-up). O carregamento dessa combinação vem das entregas 108/112 e não foi alterado aqui. Vale investigar o enquadramento numa entrega própria.
