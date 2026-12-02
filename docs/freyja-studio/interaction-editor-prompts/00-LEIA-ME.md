# Freyja Studio — Fase 09: Interaction Point Editor

Objetivo: produzir perfis reutilizáveis que definem onde um NPC chega e em qual pose executa ações do Action Composer, com Smart Objects já existentes, autoria humana e por agentes. O roadmap é uma proposta baseada na conclusão informada da fase 08, não em inspeção do código atual.

| Etapa | Arquivo | Gate |
| --- | --- | --- |
| 09.1 | 09-01-interaction-foundation.md | Contrato/API e prova de coordenadas Unity |
| 09.2 | 09-02-interaction-visual-editor.md | Posicionar e visualizar NPC e ação no Studio |
| 09.3 | 09-03-interaction-slots.md | Slots múltiplos, compatibilidade e capacidade |
| 09.4 | 09-04-unity-integration.md | Importação idempotente e execução com reserva e navegação existentes |
| 09.5 | 09-05-mcp-end-to-end-validation.md | Autoria humana e MCP, evidências no jogo |

## Envio inicial: revisão pela banca

Use também `00-pre-analise-roadmap.md`, que orienta a avaliação independente, a confrontação cruzada e a consolidação pelo coordenador. Envie o ZIP completo. Não crie specs ou código antes de aprovar o roadmap revisado.

## Após aprovação: uma feature por vez

> Use o arquivo Markdown da etapa atual como entrada do `/speckit.specify`. Consulte o roadmap revisado, a constituição do Spec Kit e as evidências da etapa anterior. Reaproveite os sistemas e agentes existentes. Siga o fluxo clarify (se necessário), plan, tasks e implement com validação. Registre evidências, bloqueios e decisões, atualize o roadmap e não inicie automaticamente a próxima etapa.

## Limites
Não reconstruir o executor do Action Composer, Smart Objects, scheduler ou ferramentas existentes. Unity é a autoridade de navegação e execução; Three.js é preview. Usar assets existentes, sem gastar créditos. A etapa 09.4 deve absorver a antiga etapa 10 (Action Runtime Integration) se a integração já estiver coberta; não manter uma etapa redundante. A migração do Schedule Editor fica para depois. Priorize colocar NPCs executando rotinas reais na ilha antes de expandir demais o Studio.
