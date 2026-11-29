# Implementation Plan: Atividade NPC de coleta de água

**Branch**: `097-npc-activity-collect-water` | **Date**: 2026-11-28 | **Spec**: [spec.md](spec.md)

**Input**: Approved spec and `.codex-attachments/.../freyja-npc-activity-collect-water.md`.

## Summary

Adicionar `collect_water` como receita declarativa sobre o pipeline comprovado por `fish`: localizar e reservar a fonte, aproximar e ocupar o slot, equipar um balde, executar um clip curto, liberar a fonte em segurança, transportar o mesmo prop a um destino de entrega configurável e concluir uma ocorrência. Só adicionar um campo opcional de destino à rotina/intent e o suporte de autoria correspondente se os contratos atuais confirmarem que a atividade não pode representar os dois pontos. Reusar animação, attachment, limpeza, Smart Object e ferramentas atuais.

## Technical Context

**Language/Version**: C# / Unity 6.3.25f1 (`6000.3.25f1`), Built-in Render Pipeline
**Primary Dependencies**: `NpcScheduling` (core/execution), Smart Objects, Navigation, NpcAnimation091, World Integration, Schedule Editor e Debug Monitor existentes
**Storage**: JSON canônico de atividades, receitas e agenda; assets próprios em `Freyja/Assets/_Project/`; fonte editável em `Source/Blender/`
**Testing**: Unity Test Runner, harness `Tools/NpcScheduleSimulator` e Play Mode na cena principal pelo Unity MCP
**Target Platform**: Unity Editor; cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`
**Project Type**: Jogo Unity 3D
**Performance Goals**: Sem polling ou alocação em Update adicional, sem repetição ilimitada de ocorrência
**Constraints**: Sem scheduler, formato paralelo, framework de equipamentos, inventário, água física, créditos Tripo ou assets pagos; preservar originais Tripo e alterações existentes
**Scale/Scope**: Uma atividade, uma fonte, um tipo de balde, um NPC demonstrador e configuração compatível com um segundo NPC

## Constitution Check

- Usar Unity MCP e Blender MCP como ambientes autoritativos: **PASS**.
- Preservar fontes originais, GUIDs/metadados e alterações de outras entregas: **PASS**.
- Manter low poly e pixels visíveis na câmera real: **PASS, requer inspeção visual no Play Mode**.
- Evidenciar comportamento real e separar de testes lógicos: **PASS, requer Play Mode**.
- Limitar mudanças ao mínimo necessário e manter núcleo puro de Unity: **PASS, condicionado à extensão opcional do segundo destino descrita abaixo**.

## Design

1. Registrar `collect_water` no catálogo e compor apenas ações já suportadas pela receita. A ocorrência usa uma ação curta validada e um único transporte; o slot é liberado depois da saída segura, antes da caminhada de entrega.
2. Acrescentar o campo opcional `deliveryTargetId` em `ScheduleEntry`/`ActivityIntent`, validação/loading e UI do Schedule Editor; valores ausentes continuam compatíveis com agendas existentes. A receita pede waypoints dessa região como destino secundário.
3. Inspecionar o GLB em Blender. Separar o balde apenas se a geometria for isolável sem buracos/artefatos; caso contrário, criar balde low poly simples, mantendo o GLB intacto. Fonte derivada, balde e exports seguem os diretórios atuais.
4. Reutilizar o attachment de prop adicionado na 10.1 e um clip local adequado ao gesto de baixar/alcançar. Separar ownership do prop do claim da fonte: o `release_slot` não pode destruí-lo antes da entrega. Prop sobrevive até `unequip_prop` ou cleanup terminal, preservando os demais fluxos como `fish`. Se nenhum clip local for reconhecível e válido no Avatar, reportar a limitação em vez de simular coleta com idle.
5. Configurar um slot e rotina real na cena principal, com atividade conhecida antes/depois. `collect_water` aparece dinamicamente no editor e o Debug Monitor mostra operação e estado da reserva.
6. Confirmar ocorrência única, limpeza/cancelamento e falha de caminho. Evitar alterar semântica global do Scheduler; reutilizar `terminalOccurrence`/deduplicação existente, já confirmado no Coordinator.

## Project Structure

```text
specs/097-npc-activity-collect-water/  # plano, pesquisa, contrato, tarefas, evidências e relatório
Freyja/Assets/_Project/NpcScheduling/Data/activities.json
Freyja/Assets/_Project/NpcScheduling/Data/execution/recipes.json
Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration/world_ivo.json
Freyja/Assets/_Project/Scripts/NpcScheduling/Core/                  # somente se o destino opcional exigir extensão
Freyja/Assets/_Project/Scripts/NpcScheduling/Execution/             # somente se a receita exigir resolução explícita
Freyja/Assets/_Project/Editor/NpcScheduleEditor/                    # controle opcional de destino
Freyja/Assets/_Project/Scenes/Ilha_Principal.unity                 # fonte/slot/rotina do NPC de demonstração
Freyja/Assets/_Project/Art/                                        # fonte/prop/prefab e metadados
Source/Blender/                                                    # fonte editável derivada, sem sobrescrever original
```

**Structure Decision**: Incrementar os contratos NPC e dados existentes. Não criar módulos, formatos ou frameworks paralelos. Arquivos C# só serão alterados se a inspeção confirmar uma lacuna pequena para segundo destino, liberação antecipada do slot ou diagnóstico.

## Complexity Tracking

Sem violações da Constituição previstas. A extensão opcional de `deliveryTargetId` só será adicionada após confirmar que o esquema atual de um `targetId` não representa fonte e destino na mesma ocorrência.
