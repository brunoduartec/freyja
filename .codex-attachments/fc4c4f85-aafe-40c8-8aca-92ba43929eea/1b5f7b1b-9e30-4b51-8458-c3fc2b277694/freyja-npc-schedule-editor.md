# Freyja — NPC Schedule Editor

**Feature:** `npc-schedule-editor` | **Etapa:** 9 de 12

**Objetivo:** permitir que o desenvolvedor crie, edite, valide e reutilize rotinas de NPCs diretamente na Unity, sem escrever C# ou editar JSON manualmente. A rotina salva deve ser exatamente a rotina consumida pelo Scheduler real. Entregar uma ferramenta funcional, não apenas um mockup.

## 1. Contexto e pré-condições

As seguintes entregas foram relatadas como concluídas: `smart-objects-foundation`, `npc-schedule-core`, `npc-activity-execution-core`, `npc-navigation-system`, `npc-animation-system`, `npc-world-integration`, `npc-integration-validation` e `npc-debug-tools`.

O projeto utiliza Unity 6 (confirmar versão exata), Spec Kit e agentes especializados. O Schedule Core foi concebido com JSON versionado, catálogo de atividades, templates, personalizações individuais, condições e prioridades. O World Integration resolve destinos simbólicos para locais reais. O Debug Monitor oferece observabilidade e controles de simulação. Verifique o que realmente existe no checkout antes de decidir APIs, paths ou nomes de classes. As especificações anteriores são contexto, não prova de implementação ou de testes aprovados.

O caso de uso mínimo é selecionar um dos três NPCs da demonstração, trocar uma atividade ou seu horário, selecionar um destino compatível, salvar e confirmar em Play Mode que o NPC passou a seguir a rotina alterada. Deve ser possível fazer isso sem assistência do Codex.

## 2. Processo de trabalho e economia de tokens

1. Leia `AGENTS.md`, regras do repositório, constitution e specs relevantes do Spec Kit. Registre branch, HEAD, `git status --short`, versão Unity, estrutura dos dados, mecanismos de carregamento, testes e baseline. Confira relatório do Integration Validation e do Debug Tools; bloqueios P0/P1 pertinentes devem ser explicitados antes de avançar.
2. Siga o fluxo Spec Kit adotado no projeto (specify, plan, tasks, implement, validate; adapte ao fluxo real). Não encerre apenas com planejamento se for possível implementar.
3. Game Designer: revise fluxo de autoria, clareza dos horários, herança e estados de erro; Implementador: crie o editor e adaptações mínimas; Validador: verifique round-trip, comportamento real e regressões. Se os agentes não estiverem disponíveis, execute os papéis sequencialmente e informe a limitação. Evite paralelismo sobre os mesmos arquivos e reenvio integral do contexto.
4. Use busca dirigida, snippets, diffs e relatórios compactos. Reaproveite helpers, componentes de UI, testes e snapshots existentes. RTK quando funcional; caso contrário comandos nativos. Use Unity MCP apenas quando necessário e confirme suas capacidades reais. Não instalar ferramentas adicionais.
5. Preserve alterações locais e arquivos não rastreados. Não fazer reset, stash, checkout destrutivo, limpeza, commit, merge ou push automático. Não sobrescrever trabalho concorrente. Se houver conflito, isole a edição e reporte.
6. Etapas incrementais: inventário e janela read-only; edição em memória e validação; persistência segura; templates/condições; preview e integração com debugger; testes e documentação. Priorize o fluxo básico de ponta a ponta antes de ampliar funcionalidades.

## 3. Arquitetura e invariantes

```text
NPC Schedule Editor (EditorWindow)
  -> sessão de edição / draft em memória
  -> catálogo + loaders + validadores + resolver existentes
  -> consulta de NPCs / destinos / capacidade de execução
  -> persistência explícita nos JSON reais
         -> importação/reload suportado pela Unity
         -> Schedule Core -> Activity Core -> NPCs reais
                                         -> Debug Monitor / snapshots
```

- JSON permanece a única fonte de verdade das rotinas, templates e regras. Não crie ScriptableObjects duplicando agendas, banco de dados paralelo, segundo scheduler ou formato alternativo de importação.
- O editor deve usar os mesmos tipos, serializer, validação semântica, expansão de templates e resolução usados no runtime/harness. Se alguma porta de leitura/escrita estiver ausente, implemente extensão pequena e testável sem duplicar regras.
- UI, AssetDatabase, Selection e SceneView ficam em assemblies de editor. Preserve o núcleo C# independente da Unity quando assim organizado. Não inclua ferramentas de autoria no player build.
- Não mutar serviços vivos, reservas, Animator ou NavMesh para fazer previews. Preview é uma decisão lógica, não uma execução física.
- O editor pode consultar catálogo e registro de locais; não é responsável por criar NPCs, novos Smart Objects, novas atividades ou animações.
- Identificadores de classes nesta especificação são conceituais. Prefira contratos existentes e organize arquivos conforme convenções do repositório.

## 4. Experiência de autoria — EditorWindow

Menu proposto: `Freyja > NPC > Schedule Editor`. Use UI Toolkit ou IMGUI conforme as convenções reais; não introduzir dependências. Janela redimensionável, rolável, navegável por teclado, com mensagens de erro próximas dos campos. Priorização funcional sobre polimento.

Layout ilustrativo:

```text
Freyja / NPC / Schedule Editor                 [Validar tudo]
NPC: [Morador 01 v] Template: [resident v]     [Localizar]
Arquivo: .../npcs/npc_01.json                 [Alterações pendentes]
[Agenda base] [Templates] [Exceções] [Preview]
00h         06h         12h         18h          24h
| idle       | wander    | sit | wander | idle    |
Horário       Atividade          Destino          Origem
00:00–08:00   idle               home             Herdado
08:00–12:00   wander             village_square   Personalizado
12:00–14:00   sit                bench_region     Individual
[+ Bloco] [Duplicar bloco] [Remover] [Copiar rotina]
Detalhes: ID | Início | Fim | Atividade | Destino | parâmetros
Validação: 0 erros / 1 aviso — lacuna em 18:00–19:00
[Desfazer] [Refazer] [Reverter] [Preview] [Salvar]
```

### 4.1 Seleção e descoberta

- Liste NPCs configurados na fonte de dados real, inclusive os não carregados na cena quando forem enumeráveis. Diferencie NPC cadastrado de personagem ativo no mundo. Exiba nome quando disponível, ID estável, template, arquivo e estado (válido, incompleto, erro, não encontrado).
- Busca por nome/ID, seleção persistente enquanto a janela permanece aberta; se o NPC desaparecer, estado vazio explícito.
- Botão para localizar o GameObject/prefab quando realmente associado e acessível. Não inventar associação por nome ou coordenada. Exibir referência não resolvida.
- Permitir abrir o JSON de origem e atualizar a lista manualmente. Abrir a janela nunca altera arquivos.
- Templates e overrides podem ter uma lista própria. Não confundir arquivos de demonstração do harness com dados do runtime.

### 4.2 Timeline de 24 horas

- Renderize blocos reais ordenados por tempo, com cor por atividade/categoria, rótulo, tooltip, origem e seleção sincronizada com a lista e formulário. Mostrar lacunas e sobreposições; não ocultar problemas pelo desenho.
- Resolução de minuto ou granularidade configurável da UI (sugestão: snap de 15 min com edição exata de minutos). O armazenamento preserva a precisão original. Use a semântica do Schedule Core.
- Editar início/fim via campos HH:mm é obrigatório. Arrastar/mover/redimensionar blocos na timeline é melhoria opcional nesta entrega se simples e seguro; não sacrificar validação ou entrega básica. Se implementado, operação gera um único passo de undo e não salva automaticamente.
- Pelo contrato anterior, intervalos são semiabertos `[start,end)`, `24:00` só no fim, meia-noite exige dois blocos e duração zero/inversão é inválida. Confirme o contrato real; ofereça mensagem clara e, se adequado, ação explícita de dividir bloco noturno. Não alterar a semântica existente.
- Um bloco pode ser selecionado, adicionado, duplicado, removido e editado. Novos IDs devem ser válidos, estáveis e únicos no escopo real. Não regenerar IDs existentes em cada save ou reordenação. Duplicação não deve criar sobreposição silenciosa.
- Lacunas permitidas pelo core devem mostrar aviso e fallback previsto, não erro bloqueante. Sobreposição inválida da base deve bloquear save. Não tratar sobreposição intencional de override como conflito da base.

### 4.3 Atividade e parâmetros

- Dropdown usa o catálogo real, com rótulo/ID e descrição disponível. Não hardcode somente `idle`, `wander` e `sit` nem adicione IDs fictícios para preencher a interface.
- Distinga `catalogada`, `executável no runtime atual` e `suporte não confirmado`; um ID declarativo não implica executor ou clip disponível. Atividades implementadas devem ser filtráveis. Mostrar atividades futuras separadamente, com aviso ao planejar uma rotina ainda inexequível. Respeitar política real de validação: não declarar prontidão física para rotina que contém atividade sem suporte.
- Renderize parâmetros exigidos pelo schema real (por exemplo target, duração/política, se de fato existentes). Não crie linguagem de ações ou um segundo editor de receitas de Activity Core. Preserve parâmetros/metadata não editados.
- Ao trocar a atividade, reavalie a compatibilidade do destino. Não substituir destino silenciosamente; sinalize a inconsistência e ofereça escolhas válidas.

### 4.4 Destinos e Smart Objects

- Use IDs simbólicos e aliases reais do Location Registry/Smart Objects. Diferencie região, ponto, objeto e slot conforme os contratos. Não gravar posição mundial, nome de GameObject ou GUID no JSON se o contrato usa IDs.
- Mostre destinos compatíveis com atividade e escopo do NPC, inclusive `home` contextual por personagem. Para `wander`, use região navegável conforme a infraestrutura; para `sit`, região/objeto que oferece a interação. Evite associar sempre um slot fixo quando a resolução real faz reserva dinâmica.
- Suporte localizar/ping do destino na Scene View, quando resolvível. Se o destino pertence a cena não carregada, diferencie referência conhecida de disponibilidade física não verificada. Não abrir/salvar cenas automaticamente.
- Valide IDs desconhecidos, ambíguos, obrigatórios ausentes e incompatibilidade comprovada. Ocupação atual de um slot é estado transitório, não invalida por si só a autoria da agenda. Não execute reservas ou testes de caminho durante cada repaint.
- Em Edit Mode sem registro runtime, use dados serializados/consulta de autoria existente ou uma leitura pontual da cena carregada. Se não for possível validar, mostre 'não verificado', não invente compatibilidade. Não criar registro paralelo persistente.

## 5. Templates e personalização individual

Usar a herança efetivamente suportada pelo Schedule Core. A especificação anterior previa template único, operações de adição/remoção/substituição por entry ID, sem herança recursiva. Confirmar os nomes reais (`templateId`, `replaceEntries` etc.) no código.

Requisitos:

- Criar um template a partir de agenda existente ou vazia, editar template, associar/desassociar template de um NPC mediante operação explícita.
- Exibir separadamente agenda-base herdada, alterações individuais e agenda resultante. Distinguir bloco herdado, substituído, adicionado ou removido, com acesso à sua origem.
- Ao editar um bloco herdado na visão de NPC, criar a personalização individual pelo contrato existente; nunca editar template global implicitamente. Permitir voltar ao valor herdado e desfazer remoção.
- Ao modificar template, mostrar NPCs dependentes, validar agendas resultantes e exigir confirmação do impacto antes de salvar. Não propagar modificações reescrevendo todos os JSON individuais. Se houver personalizações órfãs, reportar erro com origem e orientar correção; não descartar automaticamente.
- Duplicar rotina entre NPCs existentes: selecionar origem e destino, visualizar impacto e confirmar. Explicitar se está copiando a configuração herdada (template + overrides) ou, quando suportado, materializando uma agenda independente. Nunca copiar o `npcId` original, vínculo de GameObject ou endereço de arquivo. Revalidar aliases e destinos específicos do NPC receptor. Não copiar exceções narrativas implicitamente.
- Criar/cadastrar o próprio NPC físico fica para Village Population. Aqui pode-se criar arquivo de rotina para uma identidade existente reconhecida pelo runtime, se o loader suportar e se não houver colisão de IDs.

## 6. Rotinas condicionais e prioridades

Entregar autoria básica das regras já suportadas, sem introduzir novas condições ou narrativa:

- Listar/criar/editar/remover regras associadas ao NPC/escopo suportado, com ID estável, prioridade, blocos, condições e origem.
- Expor dia da semana, dia absoluto, clima e flags narrativas somente conforme o schema/validador real. Para valores sem catálogo disponível, permitir entrada validada conforme o contrato, sinalizando quando o runtime não possui integração física para a condição.
- Mostrar semântica de combinação de condições e desempate conforme core. Se existem prioridades reservadas, não disponibilizá-las como regras genéricas. Mostrar conflito de mesma prioridade, se detectado pelo validador. Não implementar expressão arbitrária, sistema de calendário, clima ou quests nesta entrega.
- Remoção de regra global ou compartilhada precisa mostrar impacto e confirmar. Não sobrescrever regras externas ao editar uma agenda-base.
- Se uma modalidade existente for complexa demais para edição visual segura, preserve todos os dados, ofereça leitura/abertura do arquivo e reporte a limitação. Não afirmar suporte completo sem testar round-trip.

## 7. Validação e preview lógico

### 7.1 Diagnósticos

Reutilizar a validação de schema/semântica do Schedule Core. Validar documento editado + contexto de referências e agenda expandida. Para template, validar todos os dependentes. Mostrar erro/aviso, arquivo, NPC/template/regra, entry ID, campo e motivo; clicar seleciona o bloco quando possível.

Validar obrigatoriamente: versão, JSON inválido, IDs duplicados, campos obrigatórios, atividade desconhecida, destino ausente/incompatível, horários inválidos, sobreposições, lacunas permitidas, referências inexistentes, operações de herança inválidas, condições/prioridades, conflitos de overrides e capacidade física quando comprovável. Separe erro de dados, aviso de prontidão de gameplay e estado de validação não disponível.

Oferecer `Validar rotina` e `Validar todas`. Validação interativa após edição com debounce ou ao concluir campos; não analisar projeto inteiro a cada tecla/repaint. Save sempre revalida a versão exata a gravar. Bloquear erros relevantes e permitir avisos conforme política real; não impedir correção de um arquivo válido por erro preexistente não relacionado em outro arquivo, salvo dependência necessária. Relatar erros externos separadamente.

### 7.2 Preview do Scheduler

- Permitir escolher dia/hora e condições simuladas suportadas, usando o resolver real sobre o draft em memória. Não exigir Play Mode, não escrever arquivos, não modificar relógio, estado de mundo ou flags reais.
- Exibir atividade, destino, janela de validade, prioridade, origem (template/base/override/fallback), motivo da resolução e próxima fronteira conhecida. Diferenciar agenda declarada de agenda resolvida. Se o resolver não oferece uma informação, mostrar indisponível.
- Timeline resolvida de um dia é desejável mediante consultas aos limites de mudança reais; pelo menos preview pontual obrigatório. Não criar segundo algoritmo nem executar 1440 consultas por repaint; reutilize cache/limites quando aplicável.
- Mostrar que resultado é intenção prevista, não posição efetiva, sucesso de navegação, disponibilidade futura ou animação.

## 8. Persistência, undo e proteção do trabalho

### 8.1 Sessão de edição

Manter draft independente do arquivo salvo e dados runtime. Indicar dirty state. `Salvar`, `Reverter`, `Desfazer`, `Refazer` operam sobre o documento selecionado (ou transação de autoria bem definida). Use mecanismo de undo do editor ou histórico limitado de snapshots do draft, sem persistir arquivos automaticamente. Documente se undo vale apenas até save; não anunciar undo persistente se inexistente. Mudar NPC, recarregar, fechar janela ou entrar em Play Mode com alterações não salvas deve oferecer salvar/descartar/cancelar quando a Unity permite interceptação. Se não permite impedir fechamento/reload, preserve draft recuperável localmente fora de Assets e explique a política; nunca salvar sem autorização.

### 8.2 Escrita segura e round-trip

- Descubra caminho canônico do JSON efetivamente lido pelo runtime. Não salvar uma cópia desconectada do jogo. Não criar caminhos a partir de texto arbitrário fora das pastas de dados autorizadas. Use UTF-8, formato legível, cultura invariável, ordenação estável quando semântica permitir, diffs mínimos.
- Ao carregar, registre fingerprint do arquivo e dependências relevantes (hash/mtime com verificação de conteúdo). Antes de salvar, detecte alteração externa (inclusive delete/rename) por Codex/Git/outra janela. Bloqueie sobrescrita silenciosa; ofereça recarregar após confirmação ou manter draft para reconciliação. Não auto-merge conflitos.
- Use serializer existente ou mecanismo de edição preservadora compatível. Round-trip sem alteração deve ser no-op ou preservar semântica e dados. Não descartar condições, campos opcionais, metadata, IDs, overrides, extensões válidas e valores que a UI não edita. Se o schema rejeita versão/campo desconhecido, abra read-only com diagnóstico; não normalize destrutivamente. Não migrar schema automaticamente.
- Valide candidato antes de escrita. Use arquivo temporário e substituição atômica apropriada à plataforma/implementação do projeto, preservando arquivo original se falhar. Não deixe .tmp/.bak dentro de Assets; mantenha `.meta`/GUID. Para operação que modifica vários arquivos, prefira limitar o MVP a uma gravação por vez ou implementar staging + rollback testado, sem alegar atomicidade global. Se falhar, preserve draft, indique o estado dos arquivos e não reporte sucesso.
- Importar/refresh apenas assets afetados, pelo fluxo existente, e confirmar leitura real do conteúdo. Evitar refresh global contínuo. A Unity gera .meta novos quando necessário; não fabricar GUIDs. Não modificar cenas ou prefabs em save de agenda.
- Falha de parse, IO, permissão ou import deve produzir diagnóstico acionável. Não sobrescrever automaticamente JSON inválido com defaults. Reverter draft não toca arquivo em disco. Mantenha dados de testes isolados.

### 8.3 Play Mode e atualização

- Padrão seguro: autoria e save em Edit Mode; durante Play Mode, consulta/preview somente leitura, salvo se existir hot reload oficial seguro já implementado. Não implementar hot reload completo nesta etapa.
- Após salvar, informe quando a alteração entra em vigor: próxima inicialização de Play Mode/reload suportado. Não dizer que NPC já mudou se ainda não recarregou.
- Se houver hot reload existente, invocar somente explicitamente, usando o host real; respeitar cancelamento, limpeza e reservas. Validar que não cria execuções duplicadas. Caso não exista, desabilitar comando com explicação.

## 9. Integração com NPC Debug Tools

- Reaproveite API de snapshots e navegação/seleção do Debug Monitor. Link/botão para abrir monitor focado no NPC, quando a interface real permitir; caso contrário, abrir a janela e informar como localizar pelo ID. Não duplicar monitor, buffer de eventos ou relógio.
- Compare intenção prevista (draft ou salvo, com identificação) com atividade real observada em Play Mode somente quando contexto e versão dos dados forem comparáveis. Mostrar fallback, estado do executor e próxima mudança pela fonte real. Nunca preencher com estados simulados na UI de runtime.
- Ofereça `Copiar diagnóstico de autoria` contendo schemaVersion, ID, path relativo, erros/avisos, resultado de preview, origem e estado dirty. Sem segredos ou caminhos pessoais absolutos. Reutilizar export de runtime existente, sem servidor MCP adicional. Documentar modo de consulta testável por Codex.

## 10. Demonstração obrigatória em Unity

Com os três NPCs existentes, sem novos assets:

1. Abrir editor, selecionar NPC A e observar agenda atual e arquivo fonte. Mostrar timeline, catálogo e destinos reais.
2. Alterar um bloco `sit` ou `wander` para outro intervalo livre e destino compatível. Verificar erro ao tentar sobreposição; corrigir e validar.
3. Preview no horário anterior e novo, evidenciando a mudança de intenção prevista; confirmar que o draft não altera o arquivo antes de salvar.
4. Salvar em Edit Mode, mostrar diff do JSON. Reabrir janela/arquivo e conferir persistência. Entrar em Play Mode pelo fluxo normal e usar relógio/Debug Monitor existente para observar mudança de comportamento; registrar snapshot real e evidência visual. Deve haver execução física, não apenas salto de relógio ou preview.
5. Em fixture/template real de demonstração, duplicar rotina para NPC B ou criar personalização herdada; verificar isolamento de NPC A/template original. Exercitar uma exceção suportada no preview. Não transformar comportamento de teste em lore definitiva.
6. Confirmar ausência de regressão no NPC C e nos protagonistas. Restaurar os dados de demonstração modificados temporariamente pelo próprio teste usando baseline controlado, sem reverter alterações de terceiros; se persistir exemplo novo, usar fixture explicitamente identificado e reportar diff.

## 11. Matriz de validação mínima

Registrar cada caso como PASS / FAIL / BLOCKED / NOT RUN, com tipo (unitário, EditMode, PlayMode, manual, harness) e evidência. Não confundir compile, teste lógico e gameplay. Automatizar os casos de domínio/persistência quando possível; UI visual exige inspeção real.

| ID | Cenário | Resultado esperado |
|---|---|---|
| SE01 | Abrir janela no Edit Mode | NPCs/arquivos reais listados; nenhum arquivo alterado. |
| SE02 | Seleção, busca e localizar NPC | Identidade correta; estado vazio se ausente. |
| SE03 | Timeline com dados reais | Horários, origem, lacunas e seleção coerentes. |
| SE04 | Adicionar/editar/remover/duplicar bloco | Draft correto; IDs únicos; nenhum save implícito. |
| SE05 | Limites 00:00, 23:59, 24:00 | Semântica do core preservada. |
| SE06 | Intervalo vazio, invertido e noturno | Erro claro ou divisão explícita suportada. |
| SE07 | Sobreposição base | Save bloqueado. |
| SE08 | Lacuna permitida | Aviso e fallback real no preview. |
| SE09 | Catálogo e suporte físico | ID futuro não é apresentado como implementado. |
| SE10 | Troca de atividade e destino | Compatibilidade revalidada, sem troca silenciosa. |
| SE11 | Destino inexistente/incompatível | Diagnóstico; save bloqueado quando erro confirmado. |
| SE12 | Alias home e cena não carregada | Escopo correto; estado não verificado honesto. |
| SE13 | Ocupação temporária de banco | Não invalida autoria nem altera reservas. |
| SE14 | Herança e personalização | Template preservado; resultado individual correto. |
| SE15 | Remover bloco herdado e restaurar | Operações válidas, sem perda de dados. |
| SE16 | Editar template compartilhado | Impacto listado e agendas dependentes validadas. |
| SE17 | Duplicar rotina entre NPCs | Identidades/aliases preservados e origem intacta. |
| SE18 | Criar/associar template | Referências válidas, sem duplicação do runtime. |
| SE19 | Regra condicional suportada | Preview muda apenas quando condições aplicáveis. |
| SE20 | Conflito de prioridade | Mesmo desempate/diagnóstico do core. |
| SE21 | Preview em memória | Mesmo resultado do resolver/harness, sem mudar mundo. |
| SE22 | Undo/redo/reverter draft | Estado correto; arquivo intocado. |
| SE23 | Troca de NPC com draft dirty | Save/descartar/cancelar ou recuperação conforme política. |
| SE24 | Round-trip sem mudança | Sem perda de campos; sem reescrita desnecessária. |
| SE25 | Save, reimportar e reabrir | Mesmo dado lido pelo loader real; GUID preservado. |
| SE26 | JSON inválido/versão não suportada | Não sobrescreve; erro e modo seguro. |
| SE27 | Alteração externa durante edição | Conflito detectado; arquivo externo preservado. |
| SE28 | Falha de IO/validação durante save | Original íntegro; draft recuperável; sem falso sucesso. |
| SE29 | Play Mode e política de reload | Comportamento documentado, sem mutação inesperada. |
| SE30 | Editar agenda pela UI e executar NPC | Mudança real de rotina comprovada com snapshots e visual. |
| SE31 | Abrir Debug Monitor/diagnóstico | Dados reais, filtro/ID correto ou limitação explícita. |
| SE32 | Reiniciar/recarregar editor | Dados salvos persistem; draft tratado conforme política. |
| SE33 | Escala de autoria (aprox. 30 NPCs) | Busca/edição responsivas, sem scans por frame; fixtures separados. |
| SE34 | Regressão e isolamento de build | Testes anteriores passam; editor fora do player; protagonistas intactos. |

Se hot reload, drag and drop ou campos condicionais opcionais não existirem, marcar seus casos pertinentes conforme escopo real, não inventar suporte. O fluxo básico, persistência, segurança e execução real são obrigatórios.

## 12. Definition of Done

- [ ] Unity compila; menu e janela funcionam; UI usa dados reais.
- [ ] Seleção, timeline, CRUD de blocos, horários, catálogo, destinos e validação funcionam sem código manual.
- [ ] Templates e personalizações suportados pelo core podem ser reutilizados e editados sem alterações globais acidentais; condições suportadas editáveis ou limitações explicitadas.
- [ ] Preview usa o resolver real e não altera estado do jogo.
- [ ] Save explícito, round-trip sem perdas, conflitos externos detectados, falhas não destroem arquivo original.
- [ ] Uma edição visual de JSON é comprovada na execução física de NPC em Play Mode; Debug Monitor confirma estado real.
- [ ] Testes anteriores e novos executados; problemas críticos corrigidos ou bloqueios reportados. Nenhuma regressão conhecida relevante.
- [ ] Ferramentas de editor isoladas de runtime e player build; sem overhead contínuo novo.
- [ ] Documentação curta e relatório de evidências entregues; caminhos e comandos reais.

Se algum requisito obrigatório estiver bloqueado, entregue o que foi implementado, com status parcial e plano de correção. Não declarar feature concluída por existir apenas UI ou JSON exportado sem consumo real pelo runtime.

## 13. Fora do escopo

- Novos comportamentos profissionais (`fish`, `collect_water`, `sweep`, etc.), ferramentas, animações, assets ou gameplay.
- Implementação de interiores, população definitiva, IA autônoma avançada, possessão, quests ou investigação.
- Editor de receitas do Activity Core, calendário/clima próprios, novo sistema de templates ou mudança de schema sem necessidade.
- Rebuild global de NavMesh, alterações em personagens jogáveis, mudança de arte do cenário.
- Timeline de múltiplos NPCs, edição em massa, arrastar blocos sofisticado e hot reload novo (posteriores se necessários).
- Servidores externos, pacotes pagos, compra de assets ou uso de créditos Tripo AI.

## 14. Relatório de entrega obrigatório

Produzir Markdown no local de relatórios já adotado, contendo:

1. Status final e baseline (versão Unity, branch/HEAD, features efetivamente encontradas e bloqueios).
2. Arquitetura real: fontes JSON, classes/APIs reaproveitadas, assemblies, persistência e reload; decisões e desvios desta especificação.
3. Guia rápido para o desenvolvedor: caminho do menu, selecionar NPC, editar/adicionar/remover bloco, escolher destino, usar templates e regras, validar, preview, salvar, executar e inspecionar. Explique avisos, undo, conflitos externos, limites de Play Mode e como cadastrar rotina para NPC existente.
4. Exemplo real antes/depois de JSON com diff curto, snapshot do Debug Monitor e caminho das evidências Play Mode. Não inventar logs ou screenshots.
5. Matriz SE01–SE34, comandos efetivamente executados, totais de testes e resultados separados por tipo. Reportar casos não executados e motivo. Se não foi possível verificar build, não marcar isolamento como comprovado por build.
6. Arquivos novos/modificados, alterações temporárias restauradas, estado final Git, defeitos, limitações e correções pendentes.
7. Contratos para a próxima feature `npc-activity-library`: como uma nova atividade catalogada e implementada passa a aparecer automaticamente no editor, quais parâmetros/destinos requer, e como validar sem mudar o editor. Não implementar a próxima feature agora.

**Resultado esperado:** o Freyja possui uma única infraestrutura de rotinas orientadas a dados, com autoria visual segura na Unity e observabilidade real. Um desenvolvedor consegue modificar o cotidiano dos moradores sem recorrer ao Codex para cada ajuste.
