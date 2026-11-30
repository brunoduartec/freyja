# Quickstart de validação — Sequência simples

Este guia descreve as verificações de aceite; sua existência não autoriza a implementação, que continuará sujeita ao fluxo de aprovação das entregas do projeto.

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
