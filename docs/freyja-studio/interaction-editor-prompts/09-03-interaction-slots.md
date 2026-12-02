# Freyja Studio — 09.3 — Interaction Slots

## Contexto e regras para o Spec Kit
Freyja é um jogo Unity de mistério em uma ilha pequena. Já possui sistemas de NPCs, Smart Objects, reservas, navegação, alinhamento, agendas, animações e ferramentas de debug. O Freyja Studio é uma aplicação local de autoria para humanos e agentes (React/Three.js, backend API-first, Docker e MCP conforme arquitetura entregue), com catálogo de assets, perfis de attachments e Action Composer. O responsável informou a conclusão das etapas 01–08; isso não comprova a implementação de cada requisito. Inspecione o repositório, AGENTS.md, constituição Spec Kit, roadmap revisado, specs, código, testes e configurações de agentes antes de especificar. Use os nomes, contratos e tecnologias reais; os nomes deste documento são conceituais.

Use este arquivo como entrada do `/speckit.specify`, após aprovação do roadmap. Desdobre requisitos verificáveis, histórias e cenários de falha; use clarify quando necessário, plan para decisões técnicas, tasks para decomposição e implement somente na fase autorizada. Reutilize os agentes implementador/validador e demais papéis existentes. Não avance para outra feature automaticamente. Registre resultados, evidências, limitações e atualize o roadmap. Não declare teste executado se não foi possível rodá-lo.

Princípios: não duplicar o Smart Object System, Action Composer, navegação, scheduler, catálogo ou sistema de attachments. Frontend e MCP usam os mesmos serviços/API e validações. Preserve a fonte de verdade e os mecanismos de revisão, concorrência, escrita atômica, sincronização e identidade estável existentes; não introduza banco ou serviço externo sem decisão justificada. O Unity é autoridade sobre execução e NavMesh; Three.js é preview. Configurações reutilizáveis por prefab/variante, não por nome de modelo ou posição absoluta no mapa. Não alterar assets de terceiros, não gastar créditos Tripo, não criar um segundo motor nem um framework universal. Use assets e clips locais; declare substituições e bloqueios. Não sobrescreva trabalho do usuário nem faça commits automáticos.

Escopo MVP: interações locais, alvos estáticos, NPC humanoide individual por slot, múltiplos slots independentes no mesmo objeto. Não inclui editor de mundo, novos sistemas de navegação, simulação de física ou NavMesh no navegador, IK, alvos móveis, sincronização de dois NPCs na mesma atividade, atividades com múltiplos destinos, economia, agricultura, diálogo, migração do Schedule Editor ou novas mecânicas de pesca. Preserve ações legadas. Adie abstrações até haver necessidade comprovada.

## Objetivo e dependências
Estender a autoria visual 09.2 para objetos com vários pontos independentes, capacidade e ações compatíveis, utilizando as semânticas do Smart Object System já existentes.

## Requisitos
- Permitir criar, selecionar, renomear, duplicar e excluir slots com IDs imutáveis; edição de nome não altera referências. Cada slot tem Approach/Use Point e compatibilidade de ações/tags segundo contrato 09.1. Permitir objetos com um slot sem overhead especial.
- Exibir todos os slots no preview e editar o selecionado. Exemplo: dois assentos de um banco, cada um com pose independente. Permitir preview de ocupação simultânea com personagens independentes quando viável, sem implementar interações sociais sincronizadas.
- Definir capacidade a partir de slots reserváveis e restrições reais existentes; não manter capacidade duplicada divergente. Se houver capacidade global inferior ao número de slots, demonstrar a regra de compatibilidade e escolha pelo sistema existente. Um slot exclusivo não comporta dois NPCs. Não adicionar motor de regras arbitrárias.
- Diferenciar configuração compartilhada por prefab de configuração específica de instância. Reutilizar overrides existentes quando necessários; o MVP pode excluir autoria de overrides web se não existir suporte, mas deve preservar os overrides Unity e declarar a limitação. Objetos instanciados possuem reservas independentes. Não criar cópias de perfil por instância por conveniência.
- Validar IDs duplicados, ações incompatíveis, slots vazios/incompletos, exclusões referenciadas e poses potencialmente sobrepostas. Avisos geométricos no preview não equivalem a testes de colisão. Exclusão não deve romper referências silenciosamente. Persistência e sincronização pela API.
- Documentar os limites do contrato quando objetos possuírem vários slots que disputem espaço físico; não criar automaticamente capacidades ou regras sem evidência do runtime.

## Critérios de aceite
1. Um banco real ou equivalente suporta dois slots com poses distintas; duplicar e salvar preserva IDs/referências corretamente.
2. Duas ações compatíveis podem ser relacionadas ao mesmo objeto sem duplicar o asset; incompatibilidade recebe erro claro.
3. Capacidade e restrições são consistentes com o Smart Object System; testes cobrem conflitos e exclusão referenciada.
4. API e preview exibem a mesma configuração, incluindo round-trip de múltiplos slots. A execução concorrente real será comprovada em 09.4.

## Não objetivos
Ações sincronizadas entre NPCs, alvos móveis, editor de filas, novo planejador de IA ou simulação de ocupação do mundo no navegador.
