# Quickstart de validação — Sequência simples

Este guia descreve as verificações de aceite; sua existência não autoriza a implementação, que continuará sujeita ao fluxo de aprovação das entregas do projeto.

## Evidência de implementação — 2026-11-30

- Gate dos clips: geração `940f2594c01d4e5984a5ea4070ad6a1d`, clips `Armature|PickUp_Table` (0.8333334 s), `Armature|Interact` (2.0 s) e `Armature|Punch_Jab` (0.8666667 s), todos preparados, sem loop e com a mesma assinatura de rig. A licença local da biblioteca é CC0 1.0. As três validações de fonte no Studio retornaram `200 { valid: true }`.
- API v1/v2 e estado/tempo da sequência: `cd Tools/FreyjaStudioProof && node --test` — 34 testes passaram, 0 falharam. Inclui regressão v1, persistência, ETag/conflito, ordem e identidade v2, validação do catálogo e mapeamento puro de fronteiras/seek.
- Sintaxe: `node --check` passou para `app.js`, `preview-scene.js`, `action-sequence-state.js` e `server.mjs`. A validação visual da página e os testes Unity ainda estão pendentes.

## Pré-requisitos

- Unity 6000.3.25f1 disponível, sem alterações não salvas na cena principal.
- Serviço Freyja Studio configurado como na [README existente](../../../Tools/FreyjaStudioProof/README.md), credencial local ativa e página disponível em `http://127.0.0.1:8009` (ou porta loopback configurada).
- Fonte publicada com três clips prontos, não-loop, da mesma geração e compatíveis com o mesmo rig. Registrar GUID/local file ID, duração e licença. A amostra da 106 não basta sozinha.
- Executar fixtures/testes Unity em clone ou cena temporária; preservar `Ilha_Principal` do usuário.

## 1. Validar persistência e contrato

No diretório `Tools/FreyjaStudioProof`:

```sh
npm test
npm start
```

Resultado esperado: toda a suíte passa; o servidor só anuncia loopback. Na página, criar sequência com três clips, reordenar, salvar, recarregar o documento e confirmar a ordem/IDs. Reiniciar o serviço e abrir novamente: mesma identidade, revisão e ordem.

Chamar o contrato de `/api/actions` descrito em [action-api.md](contracts/action-api.md): `POST` v2, `GET`, `PUT` com o ETag atual, `GET .../export` com a revisão e `POST /validate`. Enviar também ID de segmento duplicado, referência incompatível, lista vazia, quatro segmentos e ETag obsoleto. Resultados esperados: aceitação apenas de documento válido, erros de validação/conflict com campo e revisão atual, nenhum overwrite da definição válida. Repetir leitura e update de ação v1 de um único segmento.

## 2. Revisar playback e busca na página

Abrir a ação de três clips na mesma página do Studio. Reproduzir, pausar e buscar: início, meio de cada segmento, imediatamente antes da fronteira, fronteira exata, imediatamente depois e fim. Buscar adiante e voltar ao mesmo tempo.

Resultados esperados: duração total é a soma das três durações; segmento e tempo local são sempre os mesmos para o mesmo tempo absoluto; na fronteira exata ativa-se o segmento seguinte em zero; o total seleciona o último clip no fim; sem repetição ou sobreposição; a ação v1 continua com o player de um clip.

## 3. Importar e executar no Unity

Exportar a revisão atual, importar no destino temporário via fluxo existente e verificar referências e IDs dos três segmentos. Reimportar a mesma revisão e confirmar idempotência. Executar em Play Mode num NPC compatível; verificar cortes e ordem, conclusão, cancelamento no primeiro/segundo/terceiro segmento, falha de troca e desativação. Executar uma atividade legada depois.

Resultado esperado: os clips originais resolvem por GUID/local file ID; a sequência permanece uma única operação por NPC; nenhum grafo ou operação fica ativo; Animator/controller e root motion são restaurados; o comportamento legado permanece.

Por último, build de Player com uma fixture temporária que referencia cada `AnimationClip`. Resultado esperado: BuildReport inclui o asset da ação e as fontes originais de todos os clips; o runtime não depende de `AssetDatabase`.

## 4. Evidência

Registrar respostas da API, IDs/revisões, geração e clips escolhidos, pontos de seek, estado da cena, resultados Edit Mode/Play Mode/Player, Console e limitações em `report.md`. Uma ausência de três clips compatíveis bloqueia esta entrega e não autoriza reduzir silenciosamente o limite de três.


## Evidência de validação — 2026-11-30 (Unity 6000.3.25f1)

- Edit Mode `Freyja.StudioProof.Tests`: 41/41 passaram, incluindo importação v2 em ordem, idempotência e rollback de duplicata/clip inválido. `Freyja.NpcAnimation.Tests`: 12/12 passaram.
- Play Mode `StudioActionPlaybackTests`: 8/8 passaram (fronteiras exatas, delta grande, cancelamento em cada segmento, falha de troca, desativação, atividade legada). Na primeira execução, `FailedSegmentSwitchReleasesGraphAndRestoresRootMotion` falhou porque `SetActionSegment` não validava clip nulo. Corrigido em `NpcAnimatorBindings.cs` (valida clip e playable) e re-executado.
- Compilação sem erros; Console com 0 erros atuais. `NpcUnityActivityPorts` não foi alterado: continua uma operação por token.
- `git diff --check` limpo; nenhum arquivo novo sem `.meta`; cena principal sem alterações.
- Build Player (T030, macOS Standalone): `BuildPipeline.BuildPlayer` com cena temporária e a ação de três segmentos em `Resources` terminou `Succeeded`, 0 erros. O `BuildReport` inclui o asset da ação e a fonte `UAL1_Standard.fbx` dos três clips; o runtime só usa referências serializadas, sem `AssetDatabase`. Os assets temporários foram removidos. Limitação: a ação entrou por `Resources`, não por referência de cena, e o jogo não foi executado a partir do build.
- T016 (teclado, rótulos acessíveis, erro e rascunho na página existente): validado manualmente pelo usuário em 2026-11-30; detalhes por passo não registrados.
- Pendentes: T022 (revisão no navegador: playback e seek) e T032 (verificação final contra a spec). Além disso, o `report.md` não foi criado.
