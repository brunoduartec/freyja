# Pesquisa e decisões · Fundação de ações

## Estado observado

- `Tools/FreyjaStudioProof/server.mjs:590–617,735–760`: revisão, validação, serialização e rename atômico para encaixes. Reusar padrão, sem inferir suporte a ações ou coordenação entre processos.
- `Freyja/Assets/_Project/Editor/FreyjaStudioProof/StudioProofSourceCatalog.cs:70–83`: GUID e local file ID de subassets em strings, resolvidos no Editor. `StudioProofAttachmentImporter.cs:224–270` aplica transação específica de encaixe, não importação genérica de ações.
- `ActivityRecipeLoader.cs:14,51–76` valida ações e regras específicas; `NpcAnimatorBindings.cs:85–117,160–213` usa estados/layers e tickets. `ActivityExecution.cs:63–65,86–92` trata expiração e cancelamento; `wait/schedule_end` tem caminho próprio. Esses arquivos estão sob `Freyja/Assets/_Project/Scripts/NpcScheduling/`.
- `StudioProofAttachmentApplier.cs:359` usa Playables em Editor: evidência útil de mecanismo, não prova de runtime ou Player.
- As evidências anteriores de 101, 103 e 104 e os arquivos não rastreados de 105 não garantem a conclusão integral das etapas; verificar dependências específicas antes de agir.

## Decisões e alternativas

1. **Identidade**: GUID e local file ID decimal assinado como strings, com rig e geração; nomes só para exibição. Alternativa de números JavaScript é rejeitada por precisão. Remapeamento exige diagnóstico explícito.
2. **Persistência**: documento por ação em raiz versionável e uma instância escritora por raiz; revisão condicional e rename no mesmo volume. Alternativa de banco ou servidor adicional é desnecessária. Edição externa é detectada por releitura de conteúdo antes de gravar; não alegar exclusão entre processos sem mecanismo implementado.
3. **Execução**: comparar receita com bindings existentes e operação/adaptador de clip importado. Receita é mais simples para estados já mapeados, mas não garante reprodução do clip referenciado; adaptador direto exige ownership e restauração. Seleção definitiva depende da prova e deve ser documentada, sem criar classe por ação.
4. **Player**: resolver o subasset no Editor e serializar referência direta em asset incluído no Player; teste específico ou build deve comprovar uso sem `AssetDatabase`. Alternativa de resolver GUID em runtime é rejeitada por dependência de Editor.
5. **Prop e eventos**: fora desta vertical; considerar IDs/âncoras no desenho sem gravar estrutura não suportada. Alternativa de antecipar pipeline completo aumenta custo antes da prova.
6. **Contrato operacional**: API separada por recurso sobre o serviço existente, com autenticação e erros coerentes. UI, MCP específico e Docker ampliado só se necessários ao fluxo autorizado; nenhum novo serviço.

## Pontos a provar, não decisões já validadas

O clip/rig concreto, a inclusão em build, restauração de controller/root motion, cancelamento em todos os momentos relevantes e não regressão dependem de execução. Comparar diffs, registrar direitos e selecionar fixture em T001–T004; se inexistente, registrar bloqueio e não marcar o gate de runtime como aprovado.

## Comparação executável da vertical

O binding semântico atual faz `CrossFadeInFixedTime` para um estado previamente registrado no controller e não recebe uma referência de `AnimationClip`; assim não satisfaz, isoladamente, reproduzir o subasset escolhido e importado por ação. Gerar novos estados/controllers por ação acoplaria autoria a cada controller e aumentaria manutenção. A alternativa a provar é um adaptador genérico por NPC que receba uma referência serializada ao clip e controle uma operação com ownership, mantendo o Animator/controller e suas regras legadas. Um grafo Playables é candidato sem dependência nova; requer prova de preservação/restauração do controller, root motion, concorrência e desativação, e não deve tomar o Animator ocupado por uma operação legada. O scheduler e a reserva permanecem externos. A decisão de mecanismo concreto deve constar no relatório e pode mudar se a prova falhar; a seleção não constitui evidência de funcionamento.
