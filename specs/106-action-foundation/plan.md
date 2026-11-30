# Plano de implementação: Fundação de ações

**Branch**: `106-action-foundation` | **Data**: 2026-11-29 | **Spec**: [spec.md](spec.md)

## Resumo

Criar a menor vertical: API local grava uma ação com um único clip e revisão condicional; importação explícita resolve o asset original para representação serializada; fixture executa e cancela por NPC no Unity. Comparar receita baseada em estados existentes com um adaptador de clip direto, escolhendo a alternativa que efetivamente cumpra a spec e documentando limitações. As tarefas só serão executadas após a troca de modelo solicitada.

## Contexto técnico

**Linguagens**: JavaScript/Node do Studio e C# no Unity 6000.3.25f1.
**Dependências**: serviço e catálogo `Tools/FreyjaStudioProof/`, editor/execução Unity existentes, Built-in; nenhuma dependência nova presumida.
**Persistência**: JSON de ação por ID em raiz versionável dedicada; revisões derivadas de conteúdo canônico, gravação atômica e lock por ID. JSON não é dado de execução mutável. Unity serializa referências diretas no asset importado; criar `.meta` sem alterar GUID de assets existentes.
**Testes**: Node `npm test`, Edit Mode para importador/referências, Play Mode para execução/cancelamento/legado e teste Player/build de resolução; Console e compilação conforme política.
**Plataforma**: Studio local e projeto Unity `Freyja/`; player compatível com alvo configurado.
**Escopo**: uma ação, um segmento, um rig/clip de origem real, sem prop obrigatório, UI nova, timeline, eventos ou MCP de ações. Operações programáticas comuns continuam acessíveis a pessoas e agentes por HTTP.

## Constituição e gates

- GDD preservado: nenhuma mudança narrativa ou de regra de jogo; fixture não migra rotinas.
- Usar MCP Unity para implementação e teste quando disponível, com fallback documentado; compilar e conferir Console, Play Mode na cena principal ou fixture temporária justificada, sem salvar mudanças acidentais.
- Sem dependências novas nem alterações de configuração de terceiros; preservar `.meta` e fontes. Não extrapolar resultados de preview para gameplay.
- Fontes de verdade: Unity para asset/rig; JSON para autoria; projeção com revisão para runtime; estado por execução/NPC.
- Antes de concluir, atualizar tarefas com evidências, conferir limitações 104/105 e integrar à main quando a entrega estiver concluída e validada. Não antecipar isso nesta sessão.

**Rechecagem pós-design**: conforme em projeto. A viabilidade de Player e o mecanismo real de controle do Animator são gates de execução, não resultados já comprovados.

## Estrutura do projeto

```text
specs/106-action-foundation/{spec,plan,research,data-model,quickstart,tasks}.md
specs/106-action-foundation/contracts/action-api.md
Tools/FreyjaStudioProof/server.mjs, server.test.mjs, compose.yaml
Freyja/Assets/_Project/Studio/Actions/                  # raiz proposta de autoria/projeção
Freyja/Assets/_Project/Editor/FreyjaStudioProof/       # importação e testes Edit Mode
Freyja/Assets/_Project/Scripts/NpcScheduling/           # integração mínima, se necessária
Freyja/Assets/_Project/NpcAnimation091/                  # bindings e testes relevantes
```

Arquivos novos de runtime e testes devem ficar sob `_Project/`; nomes e diretórios exatos podem acompanhar a escolha documentada. `compose.yaml` só muda se necessário para a raiz de ações, sem montar toda a árvore Unity. Nenhum pacote é adicionado automaticamente.

## Sequência e decisões

1. Examinar base, pendências 104/105 e escolher clip compatível, alvo, direitos, critérios de cancelamento e verificação de Player. Preservar alterações alheias.
2. Comparar caminho receita/estado versus adaptação de clip, incluindo preservação de Animator, risco de root motion e Player. Receita limitada a estados mapeados não comprova seleção arbitrária: documentar se satisfaz a referência e o alcance real; se nenhum caminho passar, registrar bloqueio antes de expandir.
3. Implementar contrato/API e testes isolados, com revisão e gravação segura; revalidar geração no save/export e evitar conflito com revisão de encaixes.
4. Implementar pré-validação/importação idempotente com diff, confirmação, proteção contra edição externa e rollback; resolver GUID + local ID no Editor e persistir referência Unity utilizável no Player.
5. Integrar execução por NPC e testes de término, cancelamento, falha/desativação, recuperação e regressão de atividade legada; verificar explicitamente ownership e restauração. Provar Player ou teste fora do Editor com referência serializada.
6. Registrar evidências e limitações, documentação operacional e tarefas; fazer revisão independente, depois aguardar avaliação e seguir a política de integração da entrega.

## Riscos e alternativas

- Receita usa estado mapeado e pode não generalizar; um adaptador direto aumenta custo de integração e deve demonstrar ownership. Comparação e gate precedem expansão.
- Referências importadas podem funcionar apenas no Editor: Player e ausência de `AssetDatabase` em runtime são verificados explicitamente.
- Cancelamento atual pode falhar ou depender do estado do Animator; não reportar sucesso sem confirmar restauração e cleanup.
- Docker atual monta raízes restritas; extensão deve manter contenção, autenticação e escrita mínima. Uma única instância escritora por raiz é premissa operacional.
- A base da 105 está em andamento; não incluir seus arquivos na entrega, nem tomar o catálogo não publicado como prova de falha do contrato.
