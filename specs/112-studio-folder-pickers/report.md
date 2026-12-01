# Relatório de validação — 112 Seletores de pasta (modelos, animações, props)

Data: 2026-11-30 · Branch: `112-studio-folder-pickers`

## Linha de base (T001)

- `npm test` em `Tools/FreyjaStudioProof`: **36/36** antes das mudanças.
- O Unity Editor estava fechado, e por isso a linha de base EditMode não foi rodada separadamente. A suíte final abaixo cobre os testes anteriores.

## Testes automatizados finais

| Suíte | Resultado | Evidência |
|---|---|---|
| `npm test` (servidor + estado do cliente) | **43/43** | +2 testes de servidor (pasta de modelos/cancelamento; `characterId`/repreparação) e +5 testes de `source-library-state.test.mjs`; o teste de preparação existente passou a enviar `characterId` |
| Unity EditMode `Freyja.StudioProof.Tests` (`unity test --mode EditMode`, batch) | **46/46**, exit 0 | Inclui `DiscoversOnlyHumanoidCharacterModelsInModelsFolder`, `RefusesAssetsRootForModels`, `LoadsLegacySettingsWithoutModelsFolder`, `PreparationCharacterResolvesSampleAndRejectsUnknownModel` e `FolderSelectionIsDiscardedAfterRequestWasCancelled` |
| Compilação C# | sem `error CS` no `Editor.log` do batch | a execução de testes compila os assemblies do Editor |

Efeito colateral do batch: o Unity removeu o define `SENTIS_ANALYTICS_ENABLED` de `ProjectSettings.asset`. A mudança foi **revertida** por estar fora do escopo.

## Validação da UI no navegador (Chrome headless + Playwright)

O Studio do Docker (`127.0.0.1:18009`) roda a imagem construída antes desta branch. Para não alterar o serviço em uso, o servidor desta branch subiu em `127.0.0.1:18112` com:
- uma cópia das prévias reais;
- dois modelos de fixture: IvoBatista pronto e MariaPescadora não preparada;
- uma ponte simulada em diretório temporário, cujas respostas imitam o Unity.

Resultados:

- **Linhas de pasta:** grupos "Origens" (modelos, animações, props) e "Saídas preparadas". Exemplos: modelos `2 encontrados · 1 pronto`; animações `86 encontrados · 3 prontos`; saídas `Destino configurado`.
- **Perfil:** "IvoBatista · rig 33bbd756 · …/IvoBatista.prefab" vem do item `model` e é selecionado automaticamente. As 3 animações prontas aparecem filtradas por esse rig.
- **Preparar modelo:** o corpo enviado é `{"items":[{"id":"…:100100","type":"model"}]}`, sem `characterId`. Uma falha simulada aparece como "0 preparados · 1 com falha. … Simulado: Unity fechado".
- **Preparar animação:** o corpo inclui `"characterId":"1c7454b1…:2265145618601765656"`, que é o modelo escolhido.
- **Escolher pasta de modelos:** o pedido na ponte tem `category: "models"`. Durante a espera:
  - a linha mostra `waiting` e o botão "Aguardando o Unity…";
  - os outros quatro botões ficam desativados;
  - "Cancelar espera" fica visível.
- **Cancelar:** a linha mostra "Seleção cancelada no Studio; a pasta anterior foi mantida." e o caminho anterior não muda.
- **Falha do Unity** (raiz `Assets` para props): a mensagem aparece na linha de props com "A pasta anterior foi mantida.".
- **Catálogo real com a pasta de props em `Assets`:** a linha mostra que a raiz é ampla demais. Antes da correção abaixo, aparecia "272 encontrados".
- **Erros da página:** só `404 /api/document?sample=collect_water`, do documento de amostra ausente no ambiente isolado. O container atual registra o mesmo 404.

## Defeitos encontrados e corrigidos durante a validação

1. **Botão "Preparar selecionados"** (`app.js`): era registrado como `addEventListener("click", prepareSelectedSources)`, e o `PointerEvent` entrava como `resumeRequestId`, pulando o `POST`. Agora o registro é `() => prepareSelectedSources()`.
2. **Checkboxes desativados após uma preparação:** o catálogo era redesenhado com `sourcePreparationRunning` ainda `true`. Agora o `finally` redesenha a biblioteca.
3. **Pasta de props em `Assets` sem diagnóstico antigo** aparecia como válida. Agora `folderRowState` marca a raiz como inválida para modelos e props.

## Não validado nesta sessão

- **Fluxo ponta a ponta com o Unity Editor interativo**, que exige o Editor aberto em Edit Mode:
  - abrir o painel nativo;
  - preparar um modelo real (exportar o GLB de bind);
  - preparar uma animação com um modelo diferente de Ivo e abrir a combinação na prévia;
  - descartar uma seleção feita depois de cancelar.

  A lógica está coberta por testes EditMode e pela ponte simulada; falta a checagem visual no Editor (quickstart, passos 1–5).
- **Aplicação no Unity de um encaixe salvo antes da mudança (SC-004):** a reabertura e a migração pelo servidor estão cobertas por `server.test.mjs` ("fonte preparada permite criar, reabrir e migrar encaixe…"). A aplicação na cena não foi refeita.
- **Rebuild do container Docker:** o serviço em `18009` só passa a ter esta versão depois de `docker compose up -d --build` em `Tools/FreyjaStudioProof`.

## Ajuste da credencial de autoria (T035) — validado no Docker

Container recriado com `docker compose --env-file .env.studio up -d --build studio` e verificado em `http://127.0.0.1:18009/` com Chrome headless. A chave foi lida do `.env.studio` pelo script, sem ser impressa.

1. Ao abrir a página, o cabeçalho mostra "Autoria desconectada · só leitura" e o botão **Conectar**.
2. **Escolher pasta de modelos…** sem chave abre o diálogo com o motivo "Escolher a pasta de modelos exige a chave de autoria.". A linha da pasta não fica com erro.
3. Com a chave errada, o diálogo mostra "Chave recusada pelo serviço local…" e continua aberto.
4. Com a chave correta no mesmo diálogo, a escolha de pasta é retomada sozinha (linha "Aguardando o Unity…"). A seleção foi cancelada em seguida para não deixar pedido pendente na ponte.
5. **Mostrar** alterna o campo para texto. **Agora não** fecha o diálogo e descarta a ação pendente.
6. Conectar pelo cabeçalho mostra "Autoria conectada" e o botão **Desconectar**.
7. Uma nova aba com "Lembrar" marcado abre já conectada. **Desconectar** remove a chave salva.
8. Nenhum erro de JavaScript.

## Pastas padrão do projeto (T036)

Levantamento em `Freyja/Assets` (tipo de rig lido do `.meta` de cada FBX):

| Origem | Pasta padrão | Por quê |
|---|---|---|
| Modelos | `Assets/_Project/Art/Characters/Residents` | 15 moradores com rig Humanoid (`animationType: 3`), incluindo o prefab de Ivo. Ficam de fora Player004, Player_Provisorio e Gaivota, que usam rig Generic. |
| Animações | `Assets/ThirdParty/Quaternius/Universal Animation Library` | `UAL1_Standard.fbx` é Humanoid e tem 86 clips; 3 já estão prontos para Ivo. Alternativa: `Assets/Kevin Iglesias/Human Animations/Animations`, com 9 FBX de pesca. |
| Props | `Assets/_Project/Art/Props/Gameplay` | Balde, varas de pesca e acessórios de pesca. O catálogo publicado antes apontava para `Assets` inteira, com 272 itens. |
| Saídas | `Assets/_Project/Studio/Prepared/{Animations,Props}` | Padrões já existentes. |

Aplicação:
1. A pasta de modelos foi gravada em `ProjectSettings/FreyjaStudioFolders.json`. As demais já estavam lá.
2. `LoadFolders` passou a preencher origens vazias com esses padrões.
3. O catálogo foi republicado no Editor aberto com `unity command script run`, chamando `StudioProofExporter.RefreshPublishedSourceCatalog`.

Resultado no Studio do Docker:

| Linha | Itens encontrados | Prontos |
|---|---|---|
| Modelos | 16 | 0 |
| Animações | 86 | 3 |
| Props | 9 | 1 |

Na primeira republicação apareceram 17 modelos, com Ivo listado duas vezes (FBX e prefab). Agora só o prefab aparece. Não houve erros de JavaScript.

Os catálogos gerados em `Assets/_Project/Studio/Prepared/*/*.json` mudam a cada publicação e continuam fora do Git, como nas entregas anteriores.

