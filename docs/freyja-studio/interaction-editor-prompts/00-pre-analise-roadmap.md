# Pré-análise — Fase 09: Interaction Point Editor

## Missão
Atue como coordenador da banca de arquitetura existente do Freyja. Leia os cinco prompts de implementação deste pacote e confronte-os com o estado real do repositório, especialmente a fase 08 concluída. O resultado é planejamento revisado, não código nem specs.

## Preparação
Leia AGENTS.md, constituição Spec Kit, roadmap, decisões anteriores, specs e configurações dos agentes. Localize o ZIP e extraia de maneira segura se necessário, preserve originais, não sobrescreva trabalho. Se não conseguir acessar o pacote ou o repositório, declare o bloqueio. Identifique caminhos/símbolos relevantes para Smart Objects, scheduler, Action Composer, importador, catálogo, API/MCP, preview e testes. Prepare briefing factual neutro e enxuto, sem antecipar conclusões. Não carregue binários ou todo o repositório indiscriminadamente.

## Fase 1 — Avaliações independentes
Acione obrigatoriamente os quatro subagentes reais já configurados, em paralelo quando possível, sem compartilhar respostas iniciais. Descubra os nomes reais na configuração do projeto; os nomes esperados são `architecture_reviewer`, `unity_graphics_reviewer`, `frontend_ux_reviewer`, `pragmatic_reviewer`. Não recrie a banca e não simule especialistas no agente principal. Se houver falha/limite de concorrência, registre a cobertura incompleta ou execute em lotes independentes.

- Software Architect: contrato de perfil/slot, identidade prefab/instância, fonte de verdade, API/MCP, versionamento, importação e reutilização de estruturas existentes.
- Unity/Graphics Specialist: pivôs, escala, handedness, root de gameplay, root motion, NavMesh, reservas, alinhamento, integração real das ações e tolerâncias de equivalência. Questione requisitos incompatíveis com o runtime.
- Frontend/UX Specialist: reaproveitamento de preview, catálogo e gizmos, fluxo de autoria, múltiplos slots, feedback, edição concorrente, distinção entre validação visual e real.
- Pragmatic Reviewer: questionar se o editor é necessário na extensão proposta, se cinco etapas são excessivas, duplicação com Action Composer e Smart Objects, custo de manutenção/tokens e menor prova vertical que coloque NPCs em atividade no jogo.

Cada parecer deve identificar achados com gravidade, evidência (caminho/símbolo/linha ou requisito do prompt), impacto, recomendação, alternativa, teste de validação, incertezas e ordem sugerida. Limite os pareceres a 1–2 páginas de conteúdo útil. Revisores são somente leitura; não alteram arquivos nem instalam dependências.

## Fase 2 — Confrontação cruzada obrigatória
Após obter os pareceres independentes, compartilhe os quatro resultados identificados com todos os revisores. Cada agente deve confrontar as premissas e conclusões dos demais: contradições, evidências insuficientes, duplicação, alternativas melhores, dependências e riscos de suas próprias recomendações. Solicite contrapontos concretos (achado contestado, evidência, impacto e decisão sugerida). Faça uma rodada de revisão cruzada; só abra outra rodada para divergência bloqueadora que não possa ser resolvida por evidência direta. Não confunda consenso com correção. Não fabrique execução de subagentes nem seus pareceres.

## Fase 3 — Consolidação pelo coordenador
Valide evidências materiais e classifique achados como aceitos, rejeitados, adiados ou pendentes, com justificativa. Preserve divergências relevantes. Determine o que já existe, o que falta, e se etapas podem ser combinadas, reduzidas ou reordenadas. Mapeie cada prompt original para a nova sequência. Especificamente, decida se a antiga etapa 10 (Action Runtime Integration) deve ser absorvida pela 09.4 e pela integração concluída na fase 08. Não invente nova etapa sem lacuna demonstrada. Priorize autoria de perfis simples, integração real, e população da ilha antes da migração web de agendas.

## Entregáveis
Atualize o roadmap existente sem apagar histórico. Crie relatório de revisão da fase 09 no padrão de documentação do projeto, com quatro pareceres independentes, contrapontos, matriz de decisões, evidências, riscos e pendências. Roadmap deve ter etapas com escopo, dependências, reutilização, critérios de aceite, testes e condições de avanço. Registre as alterações propostas nos prompts e mantenha originais intactos. Se não houver escrita autorizada, entregue conteúdo e declare o bloqueio. Não faça commit automático.

## Encerramento
Não execute comandos do Spec Kit para criar specs, não implemente código, não altere cenas, configurações de agentes ou assets. Apresente planejamento revisado, 3–5 decisões principais, divergências, cobertura real da banca, bloqueios e primeiro prompt recomendado. Encerre para aprovação do usuário. Posteriormente, cada feature será especificada e implementada isoladamente com os agentes de desenvolvimento/validação existentes.
