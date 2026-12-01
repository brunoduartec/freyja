# Quickstart de validação — 112

## Pré-requisitos

- Unity 6000.3.25f1 com `Freyja/` aberto, fora do Play Mode e com o Console sem erros.
- Studio: `cd Tools/FreyjaStudioProof && npm start`; abrir no navegador com a credencial de autoria.
- Pasta de teste com ≥2 personagens humanoides, por exemplo `Assets/_Project/Art/Characters/Residents/Moradores060`.

## Automatizado

1. `cd Tools/FreyjaStudioProof && npm test`: tudo verde, incluindo os novos testes de `models`, `DELETE` de seleção e `characterId`.
2. Unity Test Runner (EditMode) `Freyja.StudioProof.EditModeTests`: `StudioProofSourceCatalogTests` passa com descoberta de modelos e `LoadFolders` sem `models`.

## Manual (Studio + Unity)

1. **US1:** "Escolher pasta de modelos…" → selecionar a pasta de teste → a linha mostra o caminho e "N encontrados". Marcar um modelo → "Preparar selecionados no Unity" → o modelo aparece em "Perfil disponível" sem animação preparada.
2. **US1 negativo:** escolher a pasta de props como pasta de modelos → nenhum prop listado como modelo. Escolher `Assets` → mensagem na linha e pasta anterior mantida.
3. **US2:** com o perfil escolhido, marcar uma animação e preparar → o clipe aparece na lista de animações do perfil. Escolher um prop pronto → "Usar combinação na prévia" mostra o modelo escolhido, não Ivo.
4. **US2:** trocar para outro perfil → a lista indica quantas animações estão prontas para outro modelo e oferece "Preparar para este modelo", com aviso de substituição.
5. **US3:** iniciar uma seleção e clicar em "Cancelar espera" → os botões voltam e escolher no painel do Unity depois disso não altera a pasta. Fechar o Unity e escolher uma pasta → a linha mostra a falha ou expiração.
6. **Regressão:** reabrir um encaixe e uma sequência de ação salvos antes da mudança → abrem e aplicam sem erro (SC-004).

Registrar capturas do painel "Biblioteca do projeto" e o resultado do Console em `report.md`.
