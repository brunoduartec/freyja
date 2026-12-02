---
name: unity-workflow
description: Uso econômico do Unity MCP/CLI no Freyja: consultar cena, objetos, componentes, console e Play Mode com o mínimo de tokens. Acionar ao inspecionar ou alterar estado do Editor Unity.
---
Complementa `freyja-unity-edit` (regras do projeto). Servidor `unity` em `.mcp.json` expõe uma tool por grupo (`gameobject`, `component`, `scene`, `console`...); descubra a ação pelo schema do grupo via Tool Search, sem listar tudo.

1. **Estado**: confirme editor, projeto `Freyja/` e cena ativa (`Ilha_Principal`) com o menor retorno; se o editor não responder, pare e reporte o bloqueio.
2. **Consulta mínima**: `gameobject find` por nome/caminho; peça só componentes/propriedades relevantes; hierarquia parcial e profundidade mínima. Nomes, IDs, caminhos, contagens, status e erros bastam.
3. **Cache**: reutilize IDs/caminhos até haver troca de cena, reimport ou recompilação. Não reconsulte a cena inteira para validar mudança local.
4. **C#**: leia/edite por Grep + Read por intervalo; MCP só para estado do Editor. Nunca leia `Library/Temp/Logs/obj/Builds`; nunca dump de `.unity/.prefab/.asset/.meta`; não edite YAML serializado (use APIs do Editor); preserve GUIDs e `.meta`.
5. **Lote**: agrupe edições relacionadas (`gameobject_create_many`, `job_batch`) ou um script C# de Editor reutilizável que devolva só contagens/IDs/erros. Máximo duas tentativas por erro sem evidência nova.
6. **Validação**: aguarde compilação/refresh, leia o Console desde a última verificação (não limpe para esconder falhas), teste direcionado; Play Mode só quando exigido, uma vez ao final.
7. **Screenshot** só para requisito visual: área relevante, 768–1024 px no maior lado; aumente se necessário. Nunca dispense validação visual exigida.
8. Para grupos excluídos em `.mcp.json` (build, package, diagnostics, occlusion, methodreload, timeline), use `unity command` no shell ou ajuste temporariamente os args do servidor.
