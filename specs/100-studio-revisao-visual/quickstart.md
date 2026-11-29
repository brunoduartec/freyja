# Validar a R3

1. Abrir Unity 6000.3.25f1, carregar `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity` e deixar o Editor em Edit Mode. Iniciar o serviço local e abrir a bancada.
2. A 1024 × 768, buscar Ivo, selecionar o balde, alternar as mãos e os dois clips. Reproduzir, pausar e navegar até instante em segundos. Confirmar que a busca de pose clamped permanece correta no início e fim do clip.
3. Ajustar TRS pelo teclado e pelo gizmo. Fazer um gesto por vez e confirmar que Undo e Redo recuperam os dois estados completos. Restaurar o baseline, desfazer e refazer. Redimensionar enquanto houver rascunho.
4. Aplicar uma revisão pela R2. Confirmar o selo do destino e revisão. Desfazer sem salvar, esperar até 2 s e confirmar que o selo some. Refazer, editar o binding manualmente e confirmar nova invalidação. Salvar e validar a observação de cena suja. Fechar a cena e o Editor e confirmar que a confirmação expira.
5. Abrir outra conexão local, alterar o documento e confirmar que a aba limpa atualiza em até 2 s. Com rascunho aberto, repetir e inspecionar o diff, manter o rascunho e salvar sobre o ETag correto. Provocar um segundo conflito, desconectar e reconectar, confirmando preservação e revalidação.
6. Fazer capturas em `detail` e `context` para uma revisão salva e um snapshot de rascunho. Repetir os mesmos parâmetros e comparar PNG, metadados, clip, instante e hash do snapshot. Mudar revisão ou geração durante a solicitação e confirmar que nenhum artefato é aceito como se pertencesse ao estado anterior.
7. Rodar `npm test` em `Tools/FreyjaStudioProof` e testes Edit Mode relevantes pelo Unity CLI. Recompilar e ler Console. Anexar resultados e limites em `specs/100-studio-revisao-visual/report.md`.
