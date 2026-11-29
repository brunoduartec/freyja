# Plano · Usabilidade do Freyja Studio

**Branch** `104-studio-usabilidade` · [Spec](spec.md) · [Análise de usabilidade](analise-usabilidade.md)

**Retomada:** o usuário pediu plano e tarefas agora e trocará o modelo antes da implementação.

## Resultado

O autor aponta as pastas de animações e props do projeto, encontra recursos compatíveis, ajusta o prop na mão de Ivo com controles visuais claros e salva uma definição reconhecível em `Assets/_Project/Studio/Attachments/`. Escolhe uma atividade disponível, confere a mudança e aplica a revisão ao vínculo correspondente no Unity. A interface distingue rascunho, salvo e aplicado.

## Contexto e decisões

| Área | Solução |
|---|---|
| Projeto | Unity 6000.3.25f1 Built-in. Browser, Node e Three.js existentes em `Tools/FreyjaStudioProof/`. Reutilizar o MCP R5 e o importador com Undo. |
| Pastas | Configuração persistida como referências a pastas Unity identificadas por GUID. Descobrir recursivamente com AssetDatabase, incluindo todos os subassets `AnimationClip`. Guardar GUID e localFileId como strings; caminho e nome são exibidos, não são identidade. Seleção das pastas é no fluxo do Studio com assistência do Unity Editor local. |
| Publicação | Unity prepara sob demanda ou em lotes visíveis os recursos selecionados, registra progresso e incompatibilidades por item e publica manifesto e GLBs de maneira atômica. O navegador usa a última geração válida. Uma falha parcial deixa recursos válidos utilizáveis e informa o item que falhou. Recursos adicionados só aparecem após atualizar e concluir a preparação. |
| Conteúdo | Garantir os dois destinos já suportados, `world_ivo/collect_water` e `world_ivo/fish`, com seus props existentes e a possibilidade de selecionar recursos descobertos que satisfaçam as regras do destino. Mostrar os demais destinos somente quando realmente suportados e explicar incompatibilidades. Não inferir que um clip de prévia altera o Animator do jogo. |
| Dados | JSON determinístico por UUID em `Assets/_Project/Studio/Attachments/`, com identidade, atividade, mão, TRS e revisão. Unity gera e preserva arquivos `.meta`. O serviço tem acesso apenas à raiz dedicada e às prévias publicadas. Evitar edição concorrente, escrita parcial e sobrescrita. Ler/revalidar após alterações externas, checkout e merge. |
| Fluxos anteriores | Importar ou vincular explicitamente documentos locais R5 ao novo armazenamento sem apagá-los. Manter água e pesca anteriores operantes. A compatibilidade de contratos MCP e endpoints existentes deve ser coberta. |
| Segurança e recuperação | Manter autenticação de autoria, validar raiz real e symlinks, IDs e referências. Salvar rascunho local com identidade e revisão base, avisar antes de sair e oferecer restauração/reconciliação sem sobrescrever revisão alheia. |
| Usabilidade | Priorizar seleção, prévia e ajuste; mover, girar e tamanho com gizmo e valores numéricos; escala uniforme e por eixo; modo ativo, foco, erro junto ao controle, câmera e reprodução preservadas. Captura e diagnóstico continuam acessíveis. |
| Desempenho | Preparação incremental por recurso; não impor preparação de todas as combinações. Medir volume, tempo, memória e falhas reais; impedir publicação parcial de uma geração ativa. |
| Aceite | Os sete cenários da análise incluem observação real com o usuário. Os resultados automatizados e ensaios do agente antecipam defeitos, mas não substituem a avaliação do usuário. |

## Sequência de entrega

1. Medir o fluxo existente em sessão de referência e inventariar recursos e destinos reais. Preservar a correção não integrada da T021; integrar somente depois de validada independentemente.
2. Implementar descoberta nas pastas, preparação seletiva e publicação íntegra, com testes de identidade e recuperação.
3. Reorganizar a tela para selecionar, ajustar, salvar e aplicar, melhorando gizmo, câmera, histórico, acessibilidade e recuperação.
4. Gravar definições versionáveis e integrar confirmação explícita do destino no Unity, com concorrência, importação R5 e regressão de água/pesca.
5. Validar o percurso inteiro e realizar os sete cenários com o usuário. Registrar problemas, corrigi-los e repetir os cenários afetados. Ao finalizar, integrar a branch validada à main.

## Constituição e riscos

Os ativos e a cena seguem no projeto Unity, com `.meta` e referências preservados. O MCP Unity é preferido para validação do Editor. Os controles do jogo continuam vinculados às ações existentes, enquanto a animação escolhida na prévia é referência de edição. A preparação do acervo pode ser custosa e clips podem não ser compatíveis; cada item deve ter resultado explícito. O aceite visual usa a câmera do jogo quando a alteração afeta a aparência.

[Pesquisa](research.md) · [Dados](data-model.md) · [Contratos](contracts/fluxo.md) · [Roteiro](quickstart.md) · [Tarefas](tasks.md)

## Docker solicitado pelo usuário

O front, a API e o adaptador MCP serão executados em Docker conforme o [planejamento de contêineres](docker.md). A captura, o acesso local do Codex e os volumes compartilhados com o Unity fazem parte do aceite.
