# Plano de implementação · Freyja Studio R4

**Branch** `101-studio-catalogo-pesca`\
**Data** 29/11/2026\
**Spec** [Catálogo e segundo encaixe](spec.md)\
**Retomada** A implementação começa após o usuário trocar o modelo da sessão para Luna e sinalizar que podemos retomar.

## Resumo

Preparar a nova vara do Tripo como prop versionado. No Studio, selecionar entre balde e vara com documentos independentes e reutilizar o gizmo, a prévia animada e a revisão da R3. No Unity, aplicar a vara somente a `world_ivo/fish`, reaproveitando o fluxo de diff e Undo que já funciona em `world_ivo/collect_water`. Reexportar a seleção sem trocar a identidade de assets renomeados.

## Contexto técnico

| Tema | Base e decisão |
|---|---|
| Unity | C#, Unity 6000.3.25f1 Built-in, UnityGLTF 2.25.1 já registrado. Importar o GLB e conferir escala, pivô e materiais. Usar a cena `Ilha_Principal` e os assets em `Assets/_Project`. |
| Studio | Node, JavaScript ES modules e Three.js 0.181.2. Manter o serviço em loopback, o mesmo viewport e os mesmos controles. |
| Persistência | Dois documentos físicos com ETag por arquivo. Um índice de catálogo aponta para duas amostras. Cada amostra usa o contrato de manifesto da R3 e uma geração própria. O histórico aplicado permanece separado por atividade. |
| Verificação | Node para persistência e contratos, Edit Mode para importação e destino, Play Mode para uso e limpeza da vara e regressão do balde. Conferir compilação e Console. |
| Desempenho | Registrar em um Mac o custo do mesmo ajuste no Studio e no Unity, da exportação e captura, e de 10 ciclos completos de troca. Contagens ativas retornam à base ao voltar à mesma amostra. |
| Escopo | Ivo, balde, nova vara, clips autorizados. A compatibilidade de `fish_loop` para prévia local é uma verificação anterior à publicação dessa amostra. |

## Constituição

- A definição da pesca e o modelo da vara ficam restritos à entrega. Rotinas, regras narrativas e semântica de animação seguem suas fontes atuais.
- Usar Unity MCP no Editor e Blender MCP se o GLB precisar de preparação pelo Blender. Manter versão, Built-in e pacotes atuais. Guardar fontes editáveis novas em `Source/Blender/` quando houver.
- Verificar tamanho, orientação e materiais da vara na câmera do jogo. Conferir que a coleta ainda conclui com o balde e libera prop e reserva.
- Registrar fonte, revisões, arquivos, comandos, medições e limites no relatório da entrega.

**Revisão após o desenho.** O plano respeita a constituição. A autorização do clip é uma condição de execução para a prévia de pesca e tem saída explícita na spec.

## Estrutura no projeto

| Área | Caminhos |
|---|---|
| Prop | `TripoAi/vara/` contém a entrada local. Os assets de jogo ficam em `Freyja/Assets/_Project/Art/Props/Fishing/`, com `.meta` e um prefab próprio. |
| Jogo | `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/NpcUnityActivityPorts.cs` e o vínculo existente em `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. |
| Editor | `Freyja/Assets/_Project/Editor/FreyjaStudioProof/` para seleção, exportador, resolução de referências, importador, monitor e testes Edit Mode existentes. |
| Serviço | `Tools/FreyjaStudioProof/server.mjs`, testes, `data/` e `previews/`. |
| Interface | `Tools/FreyjaStudioProof/app.js`, `index.html`, `styles.css`, `preview-scene.js` e o estado de autoria da R3. |

## Ordem de entrega

1. **Base comum.** Confirmar a fonte, a permissão do clip e o estado aplicado do balde. Preparar o prop da pesca e a seleção explícita das duas amostras. Publicar a primeira geração compatível com cada uma.
2. **US1.** Ligar documento, viewport, captura e confirmação à amostra ativa. Aplicar a vara por uma configuração de pesca isolada. Validar a vertical da edição até Play Mode.
3. **US2.** Completar filtros e diagnósticos. Provar reexportação, renomeação, referência inválida, preservação de rascunho e recuperação após falha.
4. **Fechamento.** Medir trocas e fluxos de autoria, registrar evidências e integrar a entrega validada à `main`.

[Pesquisa](research.md) · [Dados](data-model.md) · [Contrato local](contracts/catalogo-r4.md) · [Guia de validação](quickstart.md) · [Tarefas](tasks.md)
