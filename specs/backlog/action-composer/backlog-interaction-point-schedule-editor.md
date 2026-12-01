# Backlog · Interaction Point Editor e migração do Schedule Editor

**Origem:** spec 116 (T019), fora do escopo da entrega. **Atualizado:** 01/12/2026.

Itens deixados de fora para não misturar com o MCP de ações e o aceite. Cada um precisa de especificação própria antes de implementação.

## 1. Interaction Point Editor

- Editor visual para posicionar e orientar pontos de interação (onde a ação encaixa na cena, com âncora e alinhamento), hoje definidos por código e pelo Schedule Editor.
- Deve reutilizar o `StudioActionLibrary` e as portas `NpcUnityActivityPorts`, sem nova persistência paralela.
- Pré-requisito: decidir se o ponto é dado de cena (componente) ou de agenda (JSON), e preservar o formato de `activities.json` e `recipes.json` (ver spec 115).
- Verificação prevista: Play Mode com dois pontos e captura da cena.

## 2. Migração do Schedule Editor

- Atribuir uma atividade publicada (`studio_*`) a um bloco de agenda real hoje é manual: a agenda do Ivo cobre o dia todo e o loader recusa sobreposição (ver `specs/115-action-in-routine/report.md`).
- Falta uma tela ou comando que escolha o bloco a substituir, mostre o diff e grave a agenda pelo mesmo caminho validado.
- Também falta reconciliar o Schedule Editor com a biblioteca de ações (listagem, publicação e atribuição na mesma tela).
- A UI de listagem de ações (spec 117) é pré-requisito para a seleção de ação nessa tela.

## 3. Pendências ligadas ao aceite da 116

- Acceptance T015: publicar as duas ações de teste (manual e MCP), atribuí-las em um bloco de agenda escolhido pelo usuário e rodar em Play Mode com captura e Console.
- Recusa da ponte com o Unity fechado (T016): verificar com o Editor fechado, num momento em que o usuário autorizar.
- Cliente MCP do usuário (Codex / Claude Code) abrindo `image/png` e a ação criada pelo agente (T003, T012, T014 no plano manual).
