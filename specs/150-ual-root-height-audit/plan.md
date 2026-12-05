# Plano: Auditoria e aviso de altura de raiz (spec 150)

**Branch**: `150-ual-root-height-audit` (derivada da 149) · **Spec**: [spec.md](spec.md)

## Abordagem

Três peças pequenas, reaproveitando o método da 149 (quadril avaliado por playable manual com `applyRootMotion = false`):

1. **Sonda de altura** (Editor, C#): `StudioClipHeightProbe` mede, por clip Humanoid, `RootT.y` início/fim e a altura do quadril em 11 amostras num personagem de referência (Ivo), e **classifica** (`StudioRootHeightClassifier`, função pura e testada em Edit Mode).
2. **Relatório** (FR-001): item de menu/método `StudioClipHeightReport.Run(folders)` que roda a sonda em todos os clips das bibliotecas UAL e escreve `Tools/FreyjaStudioProof/validacao-manual/altura-raiz-ual.{json,md}`. Chamável por `script_eval` (MCP) e por menu.
3. **Aviso no catálogo** (FR-003/004): ao preparar um clip, `StudioProofExporter` roda a sonda nele e grava o resultado num **campo novo e opcional** do item do catálogo; o Studio repassa o campo e o seletor de animações o exibe.

## Decisões

- **Campo novo, não `diagnostic`**: `diagnostic` hoje carrega falhas e incompatibilidades (e o `state` decide se o clip serve). Um aviso de altura não pode bloquear nem ser confundido. Novo campo `heightWarning` (string, vazio = ok) e `heightClass` (`ok | perde-altura | arco`) em `StudioProofSourceCatalog.Item`. Itens antigos continuam válidos (campo ausente = vazio).
- **Classificação** (FR-002): `deltaRaiz = |rootY_fim − rootY_ini|`; `acompanha = |hipsY_fim − hipsY_ini| / deltaRaiz`; `perde-altura` se `deltaRaiz > 0,04 m` e `acompanha < 0,5`; `arco` se, além disso, o nome casa `Jump|Roll|Dash|Ninja|Leap` (lista em constante testável); senão `ok`. Perda estimada = `deltaRaiz − |Δquadril|`. Texto do aviso: "perde ~N cm de altura; o personagem pula nos cortes" ou "arco de locomoção: a altura vem do jogo".
- **Onde roda no preparo**: depois de o clip exportar com sucesso (mesmo ponto em que `item.diagnostic = ""` é limpo), dentro de `try/catch`: falha da sonda **nunca** derruba o preparo (grava vazio e `Debug.LogWarning`).
- **Sem mudar hash**: a sonda é só leitura e os campos novos não entram no `previewHash`; clips sem aviso mantêm o catálogo igual além dos campos vazios.
- **Studio**: `animation-catalog-state.js` repassa `warning` (de `heightWarning`) e `heightClass`; `animation-picker.js` mostra o texto junto ao clip (classe `.picker-warning`) sem mudar estado nem seleção. Teste Node para repasse e exibição. Sem mudança de API/MCP/schema de ação.
- **Desvio da spec (FR-006)**: a classificação é testada em Edit Mode (C#), não em Node; o Node cobre só repasse e exibição.
- **US3 (bake por clip)** não entra nesta execução: depende da decisão do autor de quais clips adotar. O relatório e o aviso entregam US1/US2; US3 reutiliza o procedimento da 149 por clip, quando houver decisão.

## Riscos

- Medir 86 clips instanciando o Ivo uma vez e avaliando o playable: custo baixo (a varredura rápida levou segundos), mas a sonda precisa destruir o grafo e o objeto sempre (`finally`).
- No preparo em lote (`PrepareAnimationBatch`) o Ivo de referência é recriado por clip; reutilizar uma instância por lote se ficar lento.
- Clips sem `RootT.y` (não Humanoid) são ignorados: classe `ok`, sem aviso.

## Verificação

Testes Edit Mode da classificação (trio Sitting corrigido = `ok`; `Death01` = `perde-altura`; `Jump_Start` = `arco`; clip plano = `ok`) e da sonda em 2 clips conhecidos; `node --test` (≥ 494 + novos) para repasse e exibição; relatório gerado e conferido contra a varredura (±1 cm); Console do Unity sem erros novos; prova no Studio: preparar `Death01` mostra o aviso e `Idle_Loop` não.
