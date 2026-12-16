# Implementation Plan: Primeira atividade profissional de NPC

**Branch**: `096-npc-first-professional-activity` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

## Summary

Implementar uma única atividade profissional com o ID existente `fish`: acrescentar a receita com operações atuais, configurar um slot de pesca no cais, usar o loop Humanoid `HumanF@Fishing01 - Loop` do pacote gratuito Human Crafting Animations FREE e acrescentar somente o attachment/cleanup de ferramenta indispensável. A agenda será salva para NPC ativo e o fluxo será demonstrado no Schedule Editor, Debug Monitor e Play Mode. O usuário autorizou a Standard Unity Asset Store EULA e a Unity Asset Library importou oficialmente os nove FBX de pesca feminina (5.93 MB), sem sobrescritas.

## Technical Context

**Language/Version**: C# no Unity 6.0.3 (Editor do projeto 6000.3.25f1), Built-in
**Primary Dependencies**: Sistemas existentes em `NpcScheduling/Execution`, `SmartObjects085`, `NpcAnimation091`, `NpcWorldIntegration092`, `NpcDebug` e `NpcScheduleEditor`
**Storage**: JSON canônico do catálogo, receitas e rotina; assets próprios em `Assets/_Project/`; asset do editor Kevin Iglesias isolado em `Assets/Kevin Iglesias/`
**Testing**: Unity Test Runner EditMode/PlayMode via Unity MCP e reprodução real no Play Mode; harness C# puro de atividades
**Target Platform**: Unity Editor, cena principal `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`
**Project Type**: Jogo Unity 3D
**Performance Goals**: Sem polling novo, scheduler duplicado ou regressão observável na rotina de NPC
**Constraints**: Uma atividade, um clip principal em loop, um prop e destino inicial; sem créditos Tripo, compra, IK, framework genérico, inventário ou mudanças em protagonistas
**Scope**: Conteúdo de pesca orientado pela agenda real de um NPC, com mudanças de código mínimas restritas a attachment/equipamento se não houver capacidade reutilizável

## Constitution Check

- Reutilizar fontes canônicas e contratos reais; não duplicar scheduler, catálogo, monitor ou editor: **PASS**.
- Distinguir rotina planejada, operação executada e observação física; registrar evidência real: **PASS**.
- Uma atividade e alterações incrementais; mudanças necessárias devem ser justificadas por lacuna comprovada: **PASS**.
- Respeitar estética, assets próprios em `_Project`, terceiros separados e preservar GUIDs/meta: **PASS**.
- Validar compilação, Console, testes pertinentes e Play Mode; usar cena/câmera real: **PASS**.
- EULA confirmada pelo usuário e importação oficial concluída; testar clip/Avatar no Editor antes de declarar compatibilidade: **PASS para aquisição; clip pendente de Play Mode**.

## Design

1. Inspecionar clips e rigs reais do grupo importado `Assets/Kevin Iglesias/.../Fishing/` (preferência `HumanF@Fishing01 - Loop`); não declarar compatibilidade sem validação no Editor.
2. Verificar NPC ativo, Avatar/Animator, locais, slots do cais e recursos de animação/equipamento existentes pelo Unity MCP e fontes canônicas.
3. Configurar `fish` na receita pela ordem real find/reserve/move/align/occupy/equip/play-loop/wait/unequip/release, compondo somente operações que sejam necessárias. Preservar ownership e cleanup em todos os resultados terminais.
4. Criar uma vara low poly no projeto se nenhum asset compatível existir; configurar slot real no cais com abordagem navegável, pose e facing.
5. Configurar binding semântico de animação e compatibilidade Humanoid por conteúdo/asset. Evitar reconfigurar o controller compartilhado além do mínimo.
6. Editar a agenda de um NPC ativo pelo Schedule Editor em Edit Mode; salvar o JSON canônico e confirmar efeito no próximo carregamento de Play Mode.
7. Capturar observação do Debug Monitor e evidência visual em momentos de loop e cleanup; testar cancelamento/desativação, disputa/falha e regressão.

## Project Structure

```text
specs/096-npc-first-professional-activity/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/activity-content-contract.md
├── tasks.md
├── evidence/
└── report.md

Freyja/Assets/_Project/NpcScheduling/Data/
├── activities.json                 # manter ID fish; atualizar label se apropriado
├── execution/recipes.json          # receita fish
└── npcs/world_integration/*.json   # uma rotina de NPC ativo

Freyja/Assets/_Project/             # slot, prefab/prop, bindings e C# mínimo se indispensável
Freyja/Assets/Kevin Iglesias/       # pacote Kevin Iglesias importado, sem edição direta
```

**Structure Decision**: Assets runtime e autoria ficam no projeto Unity existente. Documentação de decisões/evidências fica em `specs/096-npc-first-professional-activity`; assets de terceiros permanecem separados.

## Complexity Tracking

| Possible addition | Why needed | Simpler alternative rejected because |
|---|---|---|
| Operação de equipar/desequipar para uma referência de prop e Transform de mão | Só se contratos e prefab confirmarem que nenhum attachment atual cobre este ciclo | Props apenas parented manualmente não garantem visibilidade ou limpeza por execução/cancelamento |
| Capability/slot de pesca no cais | Smart Objects atual não possui candidato `fish` | A atividade precisa de reserva e pose real; usar alias para slot inexistente seria falso sucesso |
