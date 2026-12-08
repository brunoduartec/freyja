# Evidência T7 — início guiado no navegador

Servidor `python3 -m http.server 8009 --directory Tools/MysteryWeb`; navegador embutido, sem erros no Console; 116/116 testes.

| Verificação | Observado |
|---|---|
| Abertura (semente 21) | Painel «Objetivo: O que está por trás da partida de Ivo?»; selo «Pista» em Luana, Rita, Artur e no galpão; 4 pessoas com assunto aberto |
| Seção do caderno | «Pessoas para procurar» com 4 encaminhamentos ativos no início |
| Dica ociosa | Após 3 perguntas sem pista nova a dica do objetivo atual aparece («Dica: Luana não acredita…») |
| Avanço do objetivo | Ao reunir as peças do galpão o objetivo passou de O1 para O2 sem precisar propor (ajuste feito nesta rodada: objetivo avança quando há peças que sustentam a conclusão) |
| Filtro de assuntos | Sem pessoa selecionada: 4 grupos; «Mostrar todos os moradores» → 10 grupos; botão vira «Mostrar só os sugeridos» |
| Reler | Reler assunto já ouvido não gasta ação (verificado na 161) |

Teste de conteúdo (`tests/dia1.guidance.content.test.mjs`): jogador que segue o objetivo e só os encaminhamentos acusa com prova em **8 ações**; jogador sem foco (pior caso) em **17**. Limites do teste: 14 e 19.

Não coberto: partida completa até a cura pela interface com guidance; layout em 390 px; capturas de imagem (a ferramenta não grava arquivos).
