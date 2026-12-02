# Freyja Studio — 09.2 — Interaction Visual Editor

## Contexto e regras para o Spec Kit
Freyja é um jogo Unity de mistério em uma ilha pequena. Já possui sistemas de NPCs, Smart Objects, reservas, navegação, alinhamento, agendas, animações e ferramentas de debug. O Freyja Studio é uma aplicação local de autoria para humanos e agentes (React/Three.js, backend API-first, Docker e MCP conforme arquitetura entregue), com catálogo de assets, perfis de attachments e Action Composer. O responsável informou a conclusão das etapas 01–08; isso não comprova a implementação de cada requisito. Inspecione o repositório, AGENTS.md, constituição Spec Kit, roadmap revisado, specs, código, testes e configurações de agentes antes de especificar. Use os nomes, contratos e tecnologias reais; os nomes deste documento são conceituais.

Use este arquivo como entrada do `/speckit.specify`, após aprovação do roadmap. Desdobre requisitos verificáveis, histórias e cenários de falha; use clarify quando necessário, plan para decisões técnicas, tasks para decomposição e implement somente na fase autorizada. Reutilize os agentes implementador/validador e demais papéis existentes. Não avance para outra feature automaticamente. Registre resultados, evidências, limitações e atualize o roadmap. Não declare teste executado se não foi possível rodá-lo.

Princípios: não duplicar o Smart Object System, Action Composer, navegação, scheduler, catálogo ou sistema de attachments. Frontend e MCP usam os mesmos serviços/API e validações. Preserve a fonte de verdade e os mecanismos de revisão, concorrência, escrita atômica, sincronização e identidade estável existentes; não introduza banco ou serviço externo sem decisão justificada. O Unity é autoridade sobre execução e NavMesh; Three.js é preview. Configurações reutilizáveis por prefab/variante, não por nome de modelo ou posição absoluta no mapa. Não alterar assets de terceiros, não gastar créditos Tripo, não criar um segundo motor nem um framework universal. Use assets e clips locais; declare substituições e bloqueios. Não sobrescreva trabalho do usuário nem faça commits automáticos.

Escopo MVP: interações locais, alvos estáticos, NPC humanoide individual por slot, múltiplos slots independentes no mesmo objeto. Não inclui editor de mundo, novos sistemas de navegação, simulação de física ou NavMesh no navegador, IK, alvos móveis, sincronização de dois NPCs na mesma atividade, atividades com múltiplos destinos, economia, agricultura, diálogo, migração do Schedule Editor ou novas mecânicas de pesca. Preserve ações legadas. Adie abstrações até haver necessidade comprovada.

## Objetivo e dependências
Com o contrato e a prova de 09.1 aprovados, permitir ao usuário posicionar visualmente um NPC em relação a um objeto do cenário, reutilizando preview, gizmos, biblioteca de animações e Action Composer.

## Requisitos
- Criar módulo integrado ao Studio, usando componentes, rotas, catálogo e serviços existentes. Selecionar prefab/objeto interativo, personagem de referência compatível, ação composta publicada e perfil existente ou novo. Exibir referências inválidas e ausência de preview; nunca mascarar incompatibilidades.
- Mostrar objeto com pivot/eixos, piso de referência, escala, personagem e visualização de Approach Point e Use Point (posição e seta de orientação). Manipular os pontos com gizmos de translação/rotação e campos numéricos precisos; respeitar referencial local do objeto. Fornecer órbita, zoom, enquadramento, reset e undo/redo conforme padrão já adotado. Evitar movimentar acidentalmente o objeto de referência.
- Reproduzir a ação completa no personagem alinhado ao Use Point, incluindo props e eventos visuais suportados. Reutilizar sequencer, playback, scrub e lógica de seek do Action Composer. Distinguir pose de alinhamento inicial e deslocamento do clip/root motion; não alterar a configuração ao avançar timeline. Mostrar marcadores de início e destino, sem simular navegação real.
- Permitir selecionar outro personagem compatível para verificar diferenças de proporções. Não prometer contato perfeito com a geometria. Sinalizar visualmente aproximações/colisões potenciais como alerta de autoria, não como verificação do NavMesh ou colisão Unity.
- Salvar e reabrir pela API com revisão otimista, tratamento de conflitos e feedback de erros; manter draft separado de dados publicados conforme padrão existente. Preview não altera o prefab original. Exportação usa contrato 09.1.
- Validar com banco/sentar e fonte/coletar água, se disponíveis, ou equivalentes existentes. Registrar diferenças visualmente importantes e tempo/passos de configuração manual, sem exigir ferramenta externa para editar posição.

## Critérios de aceite
1. É possível criar um perfil de um único slot, selecionar a ação, ajustar aproximação e pose e salvar sem editar JSON/C# manualmente.
2. Reabrir preserva valores e posição; reprodução/seek não desloca o anchor nem duplica props.
3. Alterar o personagem não altera o perfil automaticamente; erros de assets e conflitos de edição são explícitos.
4. Testes de UI/API e evidência visual de dois casos, ou substituição documentada. Não há duplicação do preview existente.

## Não objetivos
Edição de cena inteira, navegação real no Three.js, regras de slots múltiplos ou IK.
