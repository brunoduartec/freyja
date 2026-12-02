# Freyja Studio — 09.1 — Interaction Foundation

## Contexto e regras para o Spec Kit
Freyja é um jogo Unity de mistério em uma ilha pequena. Já possui sistemas de NPCs, Smart Objects, reservas, navegação, alinhamento, agendas, animações e ferramentas de debug. O Freyja Studio é uma aplicação local de autoria para humanos e agentes (React/Three.js, backend API-first, Docker e MCP conforme arquitetura entregue), com catálogo de assets, perfis de attachments e Action Composer. O responsável informou a conclusão das etapas 01–08; isso não comprova a implementação de cada requisito. Inspecione o repositório, AGENTS.md, constituição Spec Kit, roadmap revisado, specs, código, testes e configurações de agentes antes de especificar. Use os nomes, contratos e tecnologias reais; os nomes deste documento são conceituais.

Use este arquivo como entrada do `/speckit.specify`, após aprovação do roadmap. Desdobre requisitos verificáveis, histórias e cenários de falha; use clarify quando necessário, plan para decisões técnicas, tasks para decomposição e implement somente na fase autorizada. Reutilize os agentes implementador/validador e demais papéis existentes. Não avance para outra feature automaticamente. Registre resultados, evidências, limitações e atualize o roadmap. Não declare teste executado se não foi possível rodá-lo.

Princípios: não duplicar o Smart Object System, Action Composer, navegação, scheduler, catálogo ou sistema de attachments. Frontend e MCP usam os mesmos serviços/API e validações. Preserve a fonte de verdade e os mecanismos de revisão, concorrência, escrita atômica, sincronização e identidade estável existentes; não introduza banco ou serviço externo sem decisão justificada. O Unity é autoridade sobre execução e NavMesh; Three.js é preview. Configurações reutilizáveis por prefab/variante, não por nome de modelo ou posição absoluta no mapa. Não alterar assets de terceiros, não gastar créditos Tripo, não criar um segundo motor nem um framework universal. Use assets e clips locais; declare substituições e bloqueios. Não sobrescreva trabalho do usuário nem faça commits automáticos.

Escopo MVP: interações locais, alvos estáticos, NPC humanoide individual por slot, múltiplos slots independentes no mesmo objeto. Não inclui editor de mundo, novos sistemas de navegação, simulação de física ou NavMesh no navegador, IK, alvos móveis, sincronização de dois NPCs na mesma atividade, atividades com múltiplos destinos, economia, agricultura, diálogo, migração do Schedule Editor ou novas mecânicas de pesca. Preserve ações legadas. Adie abstrações até haver necessidade comprovada.

## Objetivo e dependências
Após a fase 08, estabelecer o contrato de autoria de pontos de interação, com API e uma pequena prova vertical no Unity antes de investir no editor. Verificar primeiro se o Action Composer já contém parte desta capacidade.

## Requisitos
- Inventariar o Smart Object System real: representação de alvos, slots, reserva, capacidade, alinhamento, tipos de atividade, instâncias/prefabs, referências na cena e executor composto. Mapear dados existentes para o contrato de autoria; não criar um segundo registro de Smart Objects.
- Definir um Interaction Profile vinculado a um asset/prefab estável, com referência à ação ou categoria suportada, slot estável, ponto de aproximação e pose de utilização (posição e orientação locais ao referencial do objeto). Distinguir perfil reutilizável, instância concreta, estado de reserva runtime e possíveis overrides existentes. Não persistir ocupação transitória como configuração.
- Definir explicitamente qual transform do personagem é alinhado (root de gameplay, não quadril/mesh), convenção de escala, eixo frontal, espaço local, quaternion/rotação, pivot e conversão Unity/Three.js. Tratar variantes, transforms aninhados, rotações e escalas; rejeitar escalas não suportadas com diagnóstico, sem aproximação silenciosa. Usar o contrato de coordenadas já provado para attachments quando aplicável, mas não confundir espaço do osso com espaço do objeto.
- Reutilizar identificadores estáveis do catálogo e Action Composer; preservar referências Unity e subassets quando pertinentes. Resolver ações/objetos ausentes sem fallback silencioso. Incluir versão de schema e migração somente se necessária; API de listagem, detalhe, criação, atualização, validação e exclusão protegida por dependências. Adotar controle de revisão existente e testes de escrita concorrente. Não exigir endpoints novos se equivalentes já existirem.
- Garantir que o catálogo exporte a geometria do objeto e seu referencial local canônico, sem importar GLB de preview no runtime. Usar objetos já presentes (banco, fonte ou equivalente); se faltar asset, escolher outro real e registrar.
- Spike: criar um perfil mínimo pela API, salvar/reabrir, resolver o prefab e a ação no Unity e verificar transformação do ponto sob duas instâncias rotacionadas/transladadas. Reutilizar importador ou adaptador mínimo; integração completa fica em 09.4. Definir tolerâncias numéricas de posição/rotação antes do teste e justificar com escala/câmera do jogo. Documentar captura e comparação, bloqueios, root motion e convenção de pivôs.

## Critérios de aceite
1. Há inventário concreto com caminhos/símbolos e decisão de reaproveitamento; nenhuma infraestrutura redundante.
2. Perfil válido passa por CRUD e round-trip sem perder referências, unidades, orientação ou identidade; inválidos e conflitos de revisão falham sem corrupção.
3. Um perfil mínimo gera ponto correto em duas instâncias no Unity dentro da tolerância acordada; limitações ficam explícitas.
4. Contrato e testes disponíveis para 09.2; se a prova falhar, bloquear o avanço e revisar a arquitetura.

## Não objetivos
Editor visual completo, slots múltiplos, importação em massa, reserva nova ou runtime completo.
