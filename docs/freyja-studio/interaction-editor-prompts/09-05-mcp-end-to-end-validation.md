# Freyja Studio — 09.5 — MCP & End-to-End Validation

## Contexto e regras para o Spec Kit
Freyja é um jogo Unity de mistério em uma ilha pequena. Já possui sistemas de NPCs, Smart Objects, reservas, navegação, alinhamento, agendas, animações e ferramentas de debug. O Freyja Studio é uma aplicação local de autoria para humanos e agentes (React/Three.js, backend API-first, Docker e MCP conforme arquitetura entregue), com catálogo de assets, perfis de attachments e Action Composer. O responsável informou a conclusão das etapas 01–08; isso não comprova a implementação de cada requisito. Inspecione o repositório, AGENTS.md, constituição Spec Kit, roadmap revisado, specs, código, testes e configurações de agentes antes de especificar. Use os nomes, contratos e tecnologias reais; os nomes deste documento são conceituais.

Use este arquivo como entrada do `/speckit.specify`, após aprovação do roadmap. Desdobre requisitos verificáveis, histórias e cenários de falha; use clarify quando necessário, plan para decisões técnicas, tasks para decomposição e implement somente na fase autorizada. Reutilize os agentes implementador/validador e demais papéis existentes. Não avance para outra feature automaticamente. Registre resultados, evidências, limitações e atualize o roadmap. Não declare teste executado se não foi possível rodá-lo.

Princípios: não duplicar o Smart Object System, Action Composer, navegação, scheduler, catálogo ou sistema de attachments. Frontend e MCP usam os mesmos serviços/API e validações. Preserve a fonte de verdade e os mecanismos de revisão, concorrência, escrita atômica, sincronização e identidade estável existentes; não introduza banco ou serviço externo sem decisão justificada. O Unity é autoridade sobre execução e NavMesh; Three.js é preview. Configurações reutilizáveis por prefab/variante, não por nome de modelo ou posição absoluta no mapa. Não alterar assets de terceiros, não gastar créditos Tripo, não criar um segundo motor nem um framework universal. Use assets e clips locais; declare substituições e bloqueios. Não sobrescreva trabalho do usuário nem faça commits automáticos.

Escopo MVP: interações locais, alvos estáticos, NPC humanoide individual por slot, múltiplos slots independentes no mesmo objeto. Não inclui editor de mundo, novos sistemas de navegação, simulação de física ou NavMesh no navegador, IK, alvos móveis, sincronização de dois NPCs na mesma atividade, atividades com múltiplos destinos, economia, agricultura, diálogo, migração do Schedule Editor ou novas mecânicas de pesca. Preserve ações legadas. Adie abstrações até haver necessidade comprovada.

## Objetivo e dependências
Após 09.4, completar autoria por agentes usando a mesma API do usuário e validar o pipeline completo na ilha. Reutilizar servidor MCP, captura visual e automação já entregues nas fases anteriores.

## Requisitos
- Inventariar ferramentas MCP existentes; estender somente operações ausentes: buscar assets/ações/perfis, consultar contratos e revisões, criar/editar perfil e slots, validar, visualizar/capturar imagem, exportar configuração. Reutilizar mecanismos de preview e captura de frames, não implementar outro renderer. Se não houver suporte de screenshot comprovado, identificar caminho existente ou implementar mínimo justificado. Identificadores e nomes das operações seguem convenções reais.
- MCP delega à API, sem gravação paralela de JSON ou regras divergentes; preservar validação, controle de revisão, permissões locais e mensagens de erro. Evitar acesso amplo ao filesystem ou execução de código arbitrário. Não abrir portas públicas nem instalar serviços externos. Não permitir autoimportação destrutiva; usar os controles Unity existentes.
- Validar dois fluxos completos: humano cria perfil e agente revisa/altera pela API com atualização visível no Studio; agente cria perfil por MCP, obtém preview em ângulos/frames suficientes, humano revisa, importa e executa no Unity. Usar evidência da execução real das ferramentas, não simular chamadas. Testar edição simultânea e conflito de versão.
- Produzir um pequeno catálogo real de perfis úteis para a ilha: banco/descanso, fonte/trabalho e cais/pesca ou equivalentes com assets existentes. Usar Action Composer, attachments e agenda atual. Não criar dependência de prompts/LLM no runtime. Registrar assets ausentes e diferenças de proporção.
- Validar transições em jogo, múltiplas instâncias, competição por slot, acessibilidade e liberação de reservas. Consolidar evidências 09.1–09.4 em relatório de regressão. Medir passos/tempo de autoria de um perfil simples e documentar limitações de fidelidade do preview. Nenhuma alegação de cobertura total sem execução.
- Atualizar documentação de autoria manual/programática, exemplos mínimos, troubleshooting, rollback, roadmap e estado real da antiga etapa 10. Propor próximo foco de produção: usar agenda atual para distribuir atividades aos moradores e observar ciclo diário; não implementar migração do Schedule Editor aqui.

## Critérios de aceite
1. Um agente real consegue criar ou editar perfil por MCP, validar e obter evidência visual; alterações aparecem no Studio e são revisáveis pelo usuário.
2. Um perfil criado manualmente e outro programaticamente passam pelo mesmo pipeline de importação e execução no Unity, com evidência de jogo.
3. Testes de concorrência, integridade, referências, reservas e regressão passam ou têm bloqueios explicitados; não há duplicação de serviços.
4. Documentação descreve limites, procedimentos e próxima etapa com base no estado entregue. Se execução real não puder ser realizada, indicar quais testes ficaram pendentes e não marcar a feature como concluída.

## Não objetivos
Criar agentes novos sem necessidade, reconfigurar toda a banca, editor de agendas web, automação ilimitada ou geração de assets por IA.
