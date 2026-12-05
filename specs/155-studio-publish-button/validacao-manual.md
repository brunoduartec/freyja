# Validação manual — 155 Botão Publicar

Pré-requisitos: Studio rodando; Unity aberto no projeto, Edit Mode, cena limpa.

- **A1** Abra "Sentar no banco" (já publicada), altere algo, clique **Publicar**. Esperado: etapas Salvando → Importando → Publicando → Publicada; `recipes.json` com a revisão nova; nenhum menu do Unity usado.
- **A2** Clique **Publicar** de novo sem mudar. Esperado: "sem alterações" (`noop`).
- **A3** Ação nova ("Buscar Água" duplicada): o painel vem com ID sugerido, modelo e capability; confirme o diff. Esperado: atividade no Schedule Editor.
- **B1** Entre em Play Mode e publique: recusa com motivo; arquivos de dados inalterados.
- **B2** Feche o Unity e publique: expira em 180 s com mensagem; nada alterado.
- **B3** Salve a ação em outra aba e publique na antiga: conflito de revisão, nada importado.
- **B4** Edite `recipes.json` à mão numa atividade publicada e republique: bloqueio `recipe_manually_edited`.
- **B5** ID já usado por outra ação: `activity_id_in_use`.
- **C1** Abra `/interacao`: a ação some de "não publicadas" e aparece no seletor.
- **C2** Menu `Publicar ação como atividade` no Unity continua abrindo e planejando.

Registre aqui o resultado de cada item (data, ok/falha, observação).
