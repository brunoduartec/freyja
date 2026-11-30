# Freyja — NPC Activity: Collect Water

**Feature:** `npc-activity-collect-water`  
**Roadmap:** etapa 10.2.1 — Activity Library Expansion

## 1. Objetivo e escopo

Implemente uma atividade reconhecível de coleta de água, conduzida pela agenda real de um NPC, usando o modelo da fonte que o responsável pelo projeto colocou em `tripoai/fonte`. O modelo já contém um balde; priorize separá-lo e reutilizá-lo como prop independente. O NPC deve ir até a fonte, coletar água, transportar o balde até um destino configurável, encerrar a atividade e seguir a rotina atual.

Esta é uma expansão de conteúdo, não uma nova fundação. A prioridade é simplicidade: reutilizar o processo que funcionou na primeira atividade profissional (etapa 10.1), os clips existentes, uma fonte, um tipo de balde e um NPC demonstrando a rotina completa. Um segundo NPC pode demonstrar reutilização e disputa pelo slot.

## 2. Contexto e continuidade das features

O responsável informou que as dez entregas abaixo foram concluídas. Confirme os contratos e resultados reais no repositório; não suponha que os nomes conceituais abaixo correspondam exatamente às classes implementadas.

| Feature | Reutilização nesta entrega |
|---|---|
| `smart-objects-foundation` | Descoberta, slots, pose, aproximação, reservas e liberação. |
| `npc-schedule-core` | Catálogo, rotinas JSON, janelas, condições, prioridades e fallback. |
| `npc-activity-execution-core` | Receitas, execução, interrupções, timeout e limpeza. |
| `npc-navigation-system` | Movimentação real, chegada, cancelamento, acessibilidade. |
| `npc-animation-system` | Bindings, clips, locomoção, alinhamento e transições. |
| `npc-world-integration` | Relógio, controller e resolução dos destinos reais. |
| `npc-integration-validation` | Harness, regressões e evidências de Play Mode. |
| `npc-debug-tools` | Monitor, snapshots, histórico, motivos de falha e reservas. |
| `npc-schedule-editor` | Edição do JSON real e descoberta de atividades e destinos compatíveis. |
| `npc-first-professional-activity` (10.1) | Processo comprovado de cadastrar clip, prop, attachment, Smart Object e nova atividade. |

Inspecione primeiro o relatório e os arquivos modificados pela etapa 10.1. Não presuma que a atividade escolhida foi pesca; utilize o que efetivamente foi implementado. Se `collect_water` já estiver declarado no catálogo, complete sua execução utilizando o mesmo ID. Não crie outro catálogo, scheduler, executor, controller, sistema de equipamentos ou formato de rotina.

## 3. Preparação da sessão

- Leia `AGENTS.md`, instruções aplicáveis e convenções do Spec Kit. Consulte `git status --short` e a branch, identifique alterações preexistentes e preserve-as. Não execute reset, clean, stash, merge, commit ou push automático; não sobrescreva trabalho concorrente.
- Use o fluxo Spec Kit com spec, plano e tasks curtos, proporcionais à entrega. Game Designer avalia a sequência e aparência; Implementador produz a fatia; Validador verifica o jogo real e regressões. Se agentes não estiverem disponíveis, desempenhe essas responsabilidades sequencialmente e informe a limitação.
- Faça leituras direcionadas: pasta da fonte, processo de importação/normalização existente, implementação 10.1, catálogo, receitas, contratos de prop, navegação, Smart Objects, localização, editor e monitor. Evite reler o projeto inteiro.
- Use Unity MCP e Blender MCP quando disponíveis. Se RTK falhar, utilize comandos nativos. Não insista em ferramentas indisponíveis.

## 4. Preparar a fonte e o balde

### 4.1 Inspeção e preservação

1. Localize `tripoai/fonte` no checkout, respeitando capitalização e extensões reais. Não invente caminhos. Inspecione o modelo, hierarquia, malha, UVs, materiais, texturas, escala e geometria do balde. Preserve intactos os arquivos originais; trabalhe em cópias e salve derivados na estrutura de assets existente.
2. Reaproveite o pipeline de importação/normalização e as convenções do World Builder, se existirem. Garanta escala coerente com os NPCs, pivô da fonte no solo, materiais compatíveis com o render pipeline atual, colisores simples e posicionamento estável. Não redesenhe o modelo nem o cenário.

### 4.2 Extração do balde

- Preferência: se o balde for um objeto separado ou uma ilha de geometria destacável, duplique e separe no Blender, mantendo UVs, materiais e aparência. Se necessário, separe faces manualmente apenas quando a operação for limpa e pequena; preserve o modelo-fonte original.
- Se estiver fundido, incompleto ou a separação criar buracos/artefatos relevantes, não gaste tempo reconstruindo a malha. Modele um balde low poly simples inspirado no existente, com corpo, alça e materiais coerentes. Use Blender/Blender MCP ou geometria simples da Unity. Não utilize créditos do Tripo AI nem compre assets.
- Produza um prefab reutilizável com escala de mão, pivô/offset de encaixe ajustável e alça orientada de forma plausível. Use os mecanismos de prop da etapa 10.1; sem simulação de física no balde enquanto carregado.
- Evite duplicidade visual: o balde de cenário não deve continuar visível como se fosse o mesmo objeto nas mãos do NPC. Preferencialmente use uma versão derivada da fonte sem o balde embutido, com o prop separado; se isso comprometer a malha, deixe a fonte intacta e trate o balde fixo como decoração distinta, documentando a decisão. Não modifique o original. Não implemente estoque compartilhado de baldes.
- Se o modelo de fonte for inadequado ou inexistente, informe o bloqueio com o caminho inspecionado; não substitua silenciosamente por outro poço/fonte.

## 5. Smart Object e destinos

Configure a fonte no cenário existente em local apropriado, ou reutilize sua instância se já estiver posicionada. Use um slot inicial de `collect_water`, ID estável e compatibilidade conforme o catálogo real. Defina o ponto de aproximação sobre NavMesh, a pose/orientação voltada para a fonte e um ponto de saída seguro se o sistema exigir. A pose deve permitir alcançar a água ou borda sem interpenetrar a malha. Não coloque o NPC sobre a bacia, dentro de colisores ou em áreas não navegáveis.

Configure um destino de entrega simbólico pelo Location Registry existente, por exemplo a área externa da residência de demonstração. A atividade deve poder referenciar fonte e entrega sem coordenadas fixas nem referências específicas de um NPC no código. Reutilize a forma de parametrizar destinos/receitas do executor. Se faltar suporte a segundo destino, implemente a menor extensão compatível e testável, preferencialmente um parâmetro opcional validado no contrato atual. Não crie uma DSL ou um novo sistema de transporte. Se os contratos atuais não permitirem a extensão de forma pequena, informe o bloqueio antes de refatorar amplamente.

O destino de entrega é apenas um ponto navegável nesta versão; não precisa de interior, inventário ou outro Smart Object reservado.

## 6. Animações e prop

Inspecione primeiro os clips reais já disponíveis, inclusive os do Human Crafting Animations FREE, caso tenha sido importado na etapa 10.1:
https://assetstore.unity.com/packages/3d/animations/human-crafting-animations-free-157920

Não presuma que o pacote tenha clips específicos de coleta de água ou transporte de balde. Priorize a melhor animação local de coleta, alcance ou abaixamento compatível com a altura da fonte. Uma ação curta reconhecível é suficiente; evite exigir clips de início, loop e fim separados. Use locomoção existente para chegar e voltar; prefira uma caminhada de transporte disponível, ou a caminhada normal se a mão e o balde permanecerem visualmente coerentes. Uma adaptação simples de clip/pose é aceitável se realmente validada. Sem movimento de coleta reconhecível ou transporte plausível, declare a limitação em vez de mascará-la com idle e chamar a atividade de concluída.

Use os Avatars/rigs, catálogo de animações, bindings e pontos de encaixe já utilizados. Registre nome/caminho/origem do clip. Ajuste loop, transições e root motion conforme a natureza da ação e o sistema existente. A animação de trabalho não pode deslocar o NPC para fora do slot. Durante o transporte, o Navigation System continua responsável pelo deslocamento; evite conflito com Animator/root motion. Não introduza IK, rig novo ou sistema complexo de equipamentos. Não altere os protagonistas jogáveis.

Equipe uma instância do prefab do balde na mão apropriada, usando o attachment e offsets existentes. O prop precisa acompanhar o osso da mão durante coleta e caminhada, sem duplicação, clipping grosseiro ou colisões que prejudiquem a navegação. Preserve a mesma instância durante o transporte. O balde não precisa conter água simulada; aparência vazia ou preenchimento meramente visual são aceitáveis desde que a atividade seja reconhecível.

## 7. Receita de execução

A sequência abaixo é conceitual. Utilize as operações, estados, schema e políticas reais do Activity Core. Não introduza outro formato JSON.

```text
Relógio + rotina real → intenção collect_water
    → localizar e reservar slot compatível da fonte
    → caminhar até aproximação, alinhar e ocupar slot
    → equipar balde
    → executar ação curta de coleta (clip compatível)
    → encerrar animação de coleta e sair da pose em segurança
    → liberar reserva da fonte quando desocupada
    → caminhar até destino de entrega com o balde equipado
    → concluir entrega visual, desequipar balde
    → concluir ocorrência e reavaliar agenda atual
```

Regras essenciais:

- A reserva precede o deslocamento até a fonte, conforme os contratos existentes. Libere o slot após a saída segura, sem mantê-lo reservado durante todo o transporte. Outro NPC poderá utilizá-lo enquanto o primeiro carrega o balde.
- Execute uma coleta e um transporte por ocorrência do compromisso. Evite reiniciar a tarefa a cada tick após finalizar antes do fim da janela. Utilize a política existente de conclusão/espera/reavaliação; se necessário, mantenha um marcador mínimo de ocorrência, respeitando mudança de dia e nova janela, sem alterar a semântica geral do Scheduler. Durante a janela restante, o NPC pode aguardar no destino conforme o comportamento atual do sistema. Não implemente ciclos de abastecimento automáticos.
- Escolha uma janela de agenda suficiente para o percurso normal. Se o horário expirar, houver cancelamento, override, diálogo (quando suportado), falha de clip/prop, caminho inválido, timeout, desativação ou destruição, encerre de acordo com a política existente: interrompa movimentação e animação quando apropriado, retire o balde e libere somente os recursos pertencentes àquela execução. Não mantenha reserva órfã nem teletransporte o NPC visivelmente. Não force entrega após o término sem política explícita.
- Fonte ocupada, destino inválido ou falta de caminho devem resultar em motivo claro e fallback/retry limitado existentes, nunca espera infinita ou sucesso falso.
- Mantenha o núcleo C# puro independente de Unity. Não altere scheduler, navegação ou animação para adicionar regras específicas de água; somente extensões pequenas e reutilizáveis comprovadamente necessárias. Adapte à semântica real se ela divergir da sequência acima e explique a decisão.

## 8. Cadastro, Schedule Editor e Debug Monitor

- Cadastre `collect_water` e sua receita no catálogo real, associe clips, prop, fonte e destino de entrega usando referências existentes. Preserve o schema JSON e templates compartilhados. Documente como trocar a fonte e o destino por configuração.
- Configure a rotina de um NPC existente com uma atividade conhecida antes e outra depois. Use `Freyja > NPC > Schedule Editor` (ou menu real). Confirme que `collect_water` está disponível como executável e que os parâmetros e destinos são editáveis/validáveis de forma coerente com a UI atual. Não hardcode opções. Se precisar de um segundo campo de destino, reutilize os controles parametrizados existentes ou a menor extensão genérica; não redesenhe o editor.
- Salve pelo editor em Edit Mode, confirme o JSON correto, recarregue conforme o fluxo existente e valide a agenda real. Não implemente hot reload.
- Utilize o Debug Monitor para distinguir intenção, atividade efetiva, etapas de coleta/transporte, destino, reserva, animação, falhas e fallback. Confirme que a reserva desaparece antes da caminhada de entrega e que o NPC continua em execução com o balde. Reutilize a API/snapshot JSON; acrescente somente diagnóstico mínimo se a informação não estiver disponível. Não crie outra ferramenta.

## 9. Validação e critérios de aceite

Use Unity MCP, Test Runner e os testes C# existentes. Demonstre na cena real do Freyja. Se usar uma cena de teste intermediária, diferencie as evidências e confirme o fluxo final na ilha. Logs e testes simulados não comprovam comportamento físico. Avançar o relógio é permitido, mas deixe tempo real para os percursos e animações acontecerem.

| ID | Cenário | Resultado esperado |
|---|---|---|
| CW01 | Assets | Fonte importada com escala/material/colisores coerentes, balde independente reutilizável e originais preservados; registrar se extraído ou modelado. |
| CW02 | Autoria | Atividade aparece no Schedule Editor, fonte/entrega são resolvidas e o JSON salvo é utilizado em Play Mode. |
| CW03 | Coleta | Horário real dispara reserva, navegação, alinhamento, equipagem e ação visual reconhecível. |
| CW04 | Transporte | NPC sai da pose, libera a fonte e caminha até o destino carregando o mesmo balde, sem clipping grave. |
| CW05 | Conclusão | Entrega finaliza, prop é removido, nenhuma reserva fica presa; ocorrência não reinicia a cada tick e agenda seguinte inicia. |
| CW06 | Disputa | Dois NPCs tentam usar o slot; somente um reserva, outro segue fallback/espera limitada; slot reutilizável durante transporte. |
| CW07 | Interrupção na fonte | Cancelamento ou mudança de janela durante deslocamento/coleta retira prop, interrompe ação e libera reserva com segurança. |
| CW08 | Interrupção no transporte | Mudança de horário ou cancelamento após liberação da fonte retira balde e encerra navegação sem afetar reserva de outro NPC. |
| CW09 | Destino inacessível | Falha na fonte ou entrega tem timeout/fallback e diagnóstico, sem recurso órfão ou falso sucesso. |
| CW10 | Desativação | NPC desativado/destruído durante coleta ou transporte não deixa props nem reservas órfãos. |
| CW11 | Reutilização | Segundo NPC compatível executa a mesma atividade e prop por configuração, sem código específico de personagem. |
| CW12 | Regressão | Compilação Unity, testes relevantes e atividades anteriores (idle, wander, sit e a 10.1) permanecem funcionais. |

Obtenha evidências reais de pelo menos aproximação/coleta, transporte e entrega, com snapshots do monitor nos momentos relevantes. Teste finalização normal separadamente de cancelamento. Se a Unity ou algum MCP estiver indisponível, execute os testes possíveis e marque claramente a validação física pendente; não invente evidências. Caso falte clip adequado, reporte o nome/capacidade faltante e o que já foi concluído.

## 10. Fora do escopo

- Inventário, consumo de água, economia, quantidade de líquido, partículas, física da água, sede ou necessidades fisiológicas.
- Mecânica de coleta de água dos protagonistas; interiores das casas; construção ou remodelagem geral da vila; população completa.
- Novos frameworks, sistemas genéricos de transporte/equipamentos, importadores, IK avançado, novos rigs, refatorações amplas e compra de assets ou créditos Tripo AI.
- Novas atividades além de `collect_water`. Priorize conteúdo e configuração; qualquer código novo precisa ter justificativa objetiva.

Controle o consumo de tokens: planeje proporcionalmente, use logs/snapshots filtrados, reutilize resultados anteriores e evite capturas repetidas. Não encerre apenas com specs se o ambiente permitir implementar e validar.

## 11. Entrega final

Entregue os assets/prefabs, configuração de rotina e atividade, mudanças de código estritamente necessárias e relatório Markdown conciso contendo:

1. Caminhos reais do modelo original, fonte derivada, balde, prefab, clips, receita e JSON da rotina; origem do clip e decisão de extração ou modelagem do balde.
2. Arquivos modificados, separando assets, configuração e C#; quais capacidades da 10.1 foram reutilizadas e por que alguma extensão foi necessária.
3. Cena, NPC, janela de horário, IDs de fonte/entrega, instruções para configurar outra fonte e atribuir a atividade a outro NPC via Schedule Editor.
4. Matriz CW01–CW12 com aprovado/falhou/bloqueado/não executado, comandos, evidências e regressões. Diferencie compilação, testes lógicos e Play Mode real.
5. Limitações e pendências, inclusive qualidade das animações e eventual intervenção manual. Informe explicitamente se a atividade está pronta para uso nas rotinas dos moradores.

**Definição de sucesso:** observar um morador sair de sua rotina, ir à fonte, coletar água com o balde, liberar o ponto, caminhar carregando o balde, entregá-lo e seguir sua agenda, usando a infraestrutura já existente com o mínimo de código novo. Não é necessário simular água real.
