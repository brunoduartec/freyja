# Tarefas: ícones e layout da barra de reprodução

- [X] T001 Substituir textos dos botões de modo e vista por ícones SVG com `aria-label`, `title` e `sr-only` em `Tools/FreyjaStudioProof/templates.html`. Evidência: commit `e0bc3ffa`.
- [X] T002 Ajustar `.stage`, `.toolbar`, `.playback` e o utilitário `.sr-only` em `Tools/FreyjaStudioProof/templates.css` (`align-content: start`, botões 40×36 px). Evidência: commit `e0bc3ffa`.
- [X] T003 Verificar em Playwright, em servidor temporário na porta 8011: barra de ferramentas 36 px, área 3D 468 px, barra de reprodução logo abaixo, sem erros de página em 1300×650. Captura `/tmp/tplshots/templates-1300.png` inspecionada. Limitação: sem Unity, sem prévia do personagem.
- [X] T004 Integrar a branch `135-template-ui-icones` à `main` por fast-forward (`7f60d225` → `e0bc3ffa`).
- [ ] T005 Confirmar no Studio em uso (com o `main` atualizado) o layout com o personagem carregado no Unity.

## Notas

- A branch original foi nomeada `135-template-ui-icones`, mas o número 135 já pertencia ao rascunho de ajustes de cenário; a numeração desta spec foi regularizada para 140.
