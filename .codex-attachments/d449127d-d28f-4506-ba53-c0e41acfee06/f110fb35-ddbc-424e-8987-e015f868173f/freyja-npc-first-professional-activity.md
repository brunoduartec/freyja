# Freyja — Primeira atividade profissional de NPC

**Feature:** `npc-first-professional-activity` (etapa 10.1 da Activity Library)

## 1. Objetivo

Implemente uma única atividade profissional real, do arquivo de rotina até a representação visual em Play Mode. A prioridade é demonstrar que adicionar conteúdo ao Freyja é simples, incremental e reutilizável. Prefira pesca (`fish`) com uma animação em loop e uma vara low poly, mas escolha outra atividade do pacote se ela for comprovadamente mais simples de integrar. Não implemente mais de uma atividade nova nesta sessão.

Não crie uma nova infraestrutura de animações ou um pipeline genérico. O jogo já passou por nove entregas de fundação, integração e autoria. Esta é uma prova de extensibilidade dessas entregas, não uma nova fundação.

## 2. Contexto das features anteriores

O responsável pelo projeto informou a conclusão das nove features abaixo. Consulte as specs, relatórios e os contratos reais correspondentes no checkout; esta tabela resume a intenção arquitetural, não garante que todas as capacidades tenham sido efetivamente implementadas.

| Feature | Responsabilidade a reutilizar nesta entrega |
|---|---|
| `smart-objects-foundation` | Descoberta de objetos compatíveis, slots, aproximação, pose, reserva e liberação com ownership. |
| `npc-schedule-core` | Catálogo de atividades, JSON, horários, prioridades, templates e resolução de intenções. |
| `npc-activity-execution-core` | Receitas/operações, execução, cancelamento, timeout, fallback e limpeza de recursos. O suporte físico anterior era centrado em `idle`, `wander` e `sit`; props foram deixados para depois na especificação. |
| `npc-navigation-system` | Deslocamento real via NavMesh, chegada, cancelamento e tratamento de caminhos inacessíveis. |
| `npc-animation-system` | Bindings semânticos de clips/estados, locomoção, animações finitas/em loop, alinhamento e interrupção. Não presumir que já exista suporte a equipamentos. |
| `npc-world-integration` | Controller, relógio, contexto, carregamento das rotinas e associação dos IDs a destinos reais. |
| `npc-integration-validation` | Harness, testes e evidências da fatia integrada anterior; usar como baseline de regressão. |
| `npc-debug-tools` | Debug Monitor, snapshots reais, histórico de transições, relógio de debug e observação de reservas. |
| `npc-schedule-editor` | Autoria visual dos mesmos JSON, catálogo dinâmico e destinos compatíveis; diferencia atividade declarada de atividade executável. |

Não duplique responsabilidades. Se `fish` ou a atividade selecionada já estiver declarada no catálogo, complete sua implementação usando o mesmo ID. Não introduza outra fonte de verdade. Se houver adaptadores produzidos em `npc-unity-integration-code`, utilize os que já estiverem ativos no fluxo real.

## 3. Antes de implementar

- Leia `AGENTS.md`, instruções aplicáveis e convenções do Spec Kit. Verifique `git status --short`, branch e alterações preexistentes. Preserve-as; não faça reset, clean, stash, merge, commit ou push automático. Não sobrescreva arquivos em edição por outra sessão.
- Inspecione somente o necessário: catálogo/receitas, contratos de animação e executor, prefab e Avatar de um NPC existente, registro de locais, Smart Objects do cais ou de outro destino adequado, editor de rotinas e diagnósticos. Reutilize relatórios e testes anteriores; não releia o repositório inteiro.
- Use Game Designer para selecionar um comportamento visualmente coerente e simples; Implementador para realizar a fatia; Validador para confirmar o fluxo real e regressões. Use o fluxo Spec Kit existente, com spec/plano/tasks curtos e proporcionais. Se os agentes não estiverem disponíveis, execute as mesmas responsabilidades sequencialmente e informe isso.

## 4. Pacote de animações e escolha da atividade

Fonte preferencial: **Human Crafting Animations FREE**, Kevin Iglesias, Unity Asset Store:
https://assetstore.unity.com/packages/3d/animations/human-crafting-animations-free-157920

1. Verifique se o pacote ou clips equivalentes já estão disponíveis. Se o pacote ainda não estiver instalado, tente obtê-lo pelo fluxo oficial da Asset Store/My Assets/Package Manager, conforme as ferramentas e a sessão autenticada realmente disponíveis. Importe somente o conteúdo necessário quando a Unity permitir, preservando dependências, referências e licença. Não invente URL de download, não use cópias não autorizadas, não contorne autenticação e não solicite credenciais.
2. Se a obtenção depender de intervenção do proprietário, indique o bloqueio e o passo exato (por exemplo, adicionar o asset gratuito à conta e importar via My Assets). Se um clip equivalente local permitir avançar, use-o, indicando que a importação do pacote não foi concluída. Sem clip real adequado, não declare a prova de conceito concluída.
3. Inspecione os clips e rigs reais. Escolha uma animação em loop, sem deslocamento de raiz relevante, com poucos requisitos de alinhamento e no máximo um objeto simples na mão. Preferência: espera/ciclo de pesca em pé. Se outro clip de trabalho, por exemplo coleta ou martelada, for mais simples, escolha-o e adapte ID, prop, destino e critérios de teste. Registre em poucas linhas o clip selecionado, origem e razão. Não presuma nomes de arquivos do pacote.
4. Priorize retargeting Humanoid apenas quando o rig/Avatar existente for compatível e válido. Se o projeto utilizar outra convenção, respeite-a; não reconfigure todos os personagens nem os protagonistas. Configure loop, transições, root motion e escala conforme o Animation System existente. Não altere arquivos de terceiros desnecessariamente. Registre origem, versão disponível, licença e caminho dos assets utilizados.

## 5. Asset simples e interação física

Para pesca, procure uma vara de pesca já existente nos assets low poly do projeto. Se não houver, produza uma vara simples, por exemplo haste afunilada com cabo e linha visual opcional, usando Blender/Blender MCP ou geometria da Unity. Para outra atividade, crie o prop equivalente. Reutilize materiais e estética low poly estilizada do Freyja, sem gastar créditos do Tripo AI ou adquirir assets pagos. Mantenha escala coerente com a mão do NPC e prefab reutilizável, com pivot e offsets ajustáveis.

Configure um slot real compatível no cais existente (ou destino da atividade escolhida), com ID estável, ponto de aproximação navegável e orientação correta. Reaproveite um Smart Object adequado se já existir. Não redesenhe o cenário. Use uma área de teste isolada somente se necessário, mas demonstre o fluxo final no cenário real ou informe explicitamente o bloqueio.

Associe o prop à mão do personagem pelo mecanismo de attachment existente. Se não existir, implemente a menor extensão reutilizável necessária: uma referência de prop, ponto de encaixe real (osso da mão/Transform configurado), offsets locais e operação de equipar/desequipar integrada ao ciclo de vida da execução. O núcleo C# puro não deve depender de tipos Unity. Prefira reaproveitar operações existentes ou acrescentar somente as indispensáveis aos contratos reais. Não crie inventário, catálogo genérico de equipamentos, sistema de pooling, IK ou um framework de sockets. Uma mão e um prop são suficientes. A segunda mão não exige IK nesta prova; o resultado deve ser visualmente coerente e sem interpenetração grosseira.

O prop aparece somente quando efetivamente equipado. Limpe-o em término normal, cancelamento, falha, timeout, desativação ou destruição do NPC, sem deixar objetos órfãos ou duplicados. Não libere recursos pertencentes a outra execução. O NavMesh deve permanecer responsável pelo deslocamento; a animação de trabalho não pode arrastar o personagem para fora do slot.

## 6. Fluxo de execução real

Use o schema e as operações existentes; a sequência abaixo é conceitual, não um novo formato de JSON.

```text
Relógio real → Schedule Core resolve fish
    → Activity Execution Core inicia a ocorrência
    → Descobre e reserva slot compatível
    → Navigation move até a aproximação
    → Alinha e ocupa o ponto conforme o contrato de Smart Objects
    → Equipa a vara
    → Animation System reproduz clip em loop até fim do compromisso
    → Encerra animação e desequipa vara
    → Sai do ponto com segurança e libera a reserva
    → Retoma a agenda atual e próxima atividade
```

Não reserve somente após chegar ao objeto. Respeite as regras reais de reserva/ocupação/saída. A troca de horário e o cancelamento devem usar a política existente de limpeza e retorno à agenda. Se o destino estiver indisponível, o clip faltar, o prop falhar ou o caminho for inválido, registre a razão e utilize o fallback/timeout limitado existente. Não mantenha o NPC pescando além da janela nem reinicie a mesma atividade a cada tick.

Para pesca, não implemente lançamento/recolhimento separados, física da linha, peixe capturado, inventário, estoque, dinheiro, produtividade, mecânica de pesca dos protagonistas ou sincronização com economia. A animação em loop representa a atividade; é suficiente.

## 7. Autoria e integração com as ferramentas

- Cadastre a atividade e a receita utilizando o catálogo real e os bindings do Animation System. Não altere o Schedule Core para adicionar uma regra específica de profissão.
- Configure um NPC já existente com um compromisso de trabalho, por exemplo 07:00–12:00, precedido e seguido por uma atividade conhecida. Horários ilustrativos: escolha uma janela com tempo suficiente para caminhar e demonstrar o loop. Não altere templates compartilhados inadvertidamente.
- Abra o `Freyja > NPC > Schedule Editor` (ou menu real). Verifique que a atividade aparece automaticamente como executável quando seus requisitos estão satisfeitos e que o destino pode ser escolhido. Se já aparecia como declarada/futura, comprove a mudança de suporte. Não hardcode uma nova opção na UI. Se uma limitação impedir descoberta dinâmica, faça apenas a correção genérica indispensável e documente-a.
- Salve a rotina pelo editor em Edit Mode, confirme o JSON modificado e recarregue conforme o fluxo existente. Não implemente hot reload novo.
- Observe o fluxo no Debug Monitor real: intenção, atividade efetiva, etapa, destino, reserva, animação e falha/fallback. Use snapshot/exportação JSON existente; acrescente diagnóstico de prop somente se necessário e de forma mínima. Não crie outro monitor.

## 8. Testes e critérios de aceite

Utilize Unity MCP e Unity Test Runner quando disponíveis, além dos testes C# existentes. Não use mocks como prova de movimento, animação ou interação física. Não dependa de uma captura estática para demonstrar ciclo completo. Prefira snapshots pequenos e evidências visuais nos momentos relevantes.

| Caso | Resultado obrigatório |
|---|---|
| P01 — Asset e clip | Clip real, prop coerente, rig compatível e origem registrada; nenhuma dependência paga. |
| P02 — Autoria | Atividade reconhecida pelo editor, destino compatível, save modifica o JSON correto; execução usa a agenda salva. |
| P03 — Fluxo normal | Em Play Mode, relógio dispara atividade, NPC reserva, caminha, alinha, equipa, executa loop por múltiplos ciclos e termina. |
| P04 — Visual | NPC estável no chão, orientado ao destino, ferramenta acompanha a mão, sem deslocamento indevido ou interpenetração grosseira. |
| P05 — Fim da janela | Animação encerrada, prop removido, reserva liberada e próxima atividade efetivamente iniciada. |
| P06 — Interrupção | Cancelar ou mudar horário durante atividade; cleanup completo, sem recursos órfãos. Testar também desativação do NPC. |
| P07 — Disputa/falha | Outro NPC tenta usar slot ocupado ou destino inacessível; sem dupla reserva, espera infinita ou falso sucesso; diagnóstico correto. |
| P08 — Reutilização | Associar a mesma atividade e clip a um segundo NPC compatível sem código específico de personagem. Pode ser teste isolado ou sequencial. Se rigs forem incompatíveis, registre o bloqueio, não faça migração geral. |
| P09 — Regressão | Compilação Unity, testes existentes relevantes e fluxo `idle`/`wander`/`sit` permanecem funcionais; protagonistas não sofrem alterações. |

Avançar o relógio pelo Debug Monitor é permitido, mas deixe tempo real suficiente para cada ação física ocorrer. Teste o término normal separadamente do cancelamento. Se Unity/MCP não estiver acessível, execute o que for possível e marque Play Mode como pendente; não simule evidência de execução física.

## 9. Restrições de escopo e consumo de tokens

- Uma única atividade nova, um único clip principal em loop, um único tipo de prop, um destino inicial. Um NPC demonstra a rotina completa; um segundo demonstra reutilização/disputa quando aplicável.
- Não implemente Animation Importer, pipeline geral de conteúdo, IK, novos controllers de NPC, novos schedulers, DSL, framework de equipamentos, novas profissões, população completa, interiores ou narrativa.
- Sem créditos Tripo AI, compras, alterações extensas em cenas, assets de terceiros ou animações/controles dos protagonistas.
- Planejamento curto, leituras direcionadas, logs filtrados, screenshots somente em marcos necessários. Use RTK se disponível; se falhar, utilize comandos nativos sem insistir.
- Se encontrar deficiência arquitetural, prefira a menor correção testável. Não amplie o escopo para refatorar todo o sistema. Documente bloqueios maiores e pare nesse ponto se impedirem a fatia funcional.

## 10. Entrega final

Entregue código/configurações/assets reais, specs proporcionais e um relatório curto contendo:

1. Atividade/ID escolhido, justificativa, pacote/clip utilizado, origem/licença e caminho do prop.
2. Arquivos e sistemas modificados, separando configuração, assets e C# novo; destaque por que qualquer mudança estrutural foi indispensável.
3. Menu, cena, NPC e passos para reproduzir o fluxo pelo Schedule Editor e Debug Monitor; caminho do JSON real.
4. Matriz P01–P09 com aprovado/falhou/bloqueado/não executado, comandos e evidências reais (logs, snapshots, capturas relevantes). Diferencie testes simulados de Play Mode real.
5. Guia curto, preferencialmente 5–8 passos, para adicionar outra atividade semelhante com o mínimo de código. Inclua onde configurar clip, prop, Smart Object, receita e agenda; não invente paths.
6. Pendências, limitações, eventuais intervenções manuais de download e recomendação explícita sobre se podemos expandir a Activity Library.

**Definição de sucesso:** um morador executa uma nova atividade de trabalho reconhecível no mundo do Freyja, conduzida pela sua agenda real e pelos sistemas existentes; a ferramenta é removida e a reserva liberada ao terminar; outra atividade semelhante pode ser cadastrada com esforço pequeno. O objetivo não é aumentar a quantidade de infraestrutura, mas comprovar que a já criada permite produzir conteúdo.
