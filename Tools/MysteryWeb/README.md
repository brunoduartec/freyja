# Freyja — A partida de Ivo

Amostra web local da spec `009-sistema-misterio`: três personagens, oito evidências, falas sequenciais, apresentação de pistas e proposta explícita de explicação. O conteúdo autoral está em `data/case.json`; aplicação, testes, busca de caminhos e exportações usam as mesmas regras. Sem instalação de pacotes, framework ou backend.

## Abrir

Na raiz do repositório, com Python 3:

```sh
python3 -m http.server 8009 --directory Tools/MysteryWeb
```

Abra <http://localhost:8009>. O servidor usado no QA foi encerrado após a revisão; o comando acima inicia uma nova sessão. Não abra `index.html` diretamente por `file://`, pois o navegador precisa carregar o JSON por HTTP.

Clique num rosto, escolha um assunto e avance as falas. Examine os pontos do mapa; seus nomes aparecem ao passar o mouse ou focar por teclado. As evidências conhecidas permanecem disponíveis durante a conversa. Selecione uma explicação e marque as fontes que a sustentam para propor a conclusão. A coleta sozinha não encerra a amostra.

A barra de revisão troca cenários ou simula a perda de uma fonte. Isso bloqueia falas novas e preserva relatos já registrados. Reiniciar limpa o estado da rodada e reaplica somente a preparação do cenário escolhido. Não há salvamento entre sessões.

## Verificar e exportar

Com Node.js 22, na raiz do repositório:

```sh
node --test Tools/MysteryWeb/tests/*.test.mjs
node Tools/MysteryWeb/scripts/validate.mjs --case Tools/MysteryWeb/data/case.json --all-losses 2
node Tools/MysteryWeb/scripts/export-dossier.mjs --case Tools/MysteryWeb/data/case.json --out Source/Narrative/mvp-arrival
```

O validador gera `Source/Narrative/mvp-arrival/validation-report.md` e encerra com erro se faltar caminho em qualquer cenário entregue. O exportador gera `dossier.md` e `clue-map.mmd` a partir do JSON; não edite essas cópias à mão.

## Dia 1 · Artur (spec 161)

Segundo caso, gerado do grafo de pistas (`docs/design/grafo-pistas-dia1.json`) e do texto autoral (`data/dia1-texto.json`):

```sh
node Tools/MysteryWeb/scripts/build-dia1.mjs --graph docs/design/grafo-pistas-dia1.json --text Tools/MysteryWeb/data/dia1-texto.json --out Tools/MysteryWeb/data/case-dia1.json
```

Abra <http://localhost:8009/?case=dia1> (opcional `&seed=N` para repetir o sorteio da vítima). O seletor "Caso" alterna com o caso da 009.

- **Relógio:** 24 ações. Examinar e Perguntar gastam 1; Mostrar, ler o caderno, confrontar e propor não gastam. Sem ações, o pôr do sol resolve o dia.
- **Lagarto:** depois de uma pista que leve à horta, "Procurar o lagarto" (1 ação). Escolha a pessoa e marque as peças; o painel diz se a acusação é «Sustentada» (duas peças de sinal com origens distintas, nenhuma refutada) ou um chute. Entrega errada custa 3 ações e o lagarto volta à horta. Entrega certa cura Artur.
- **Sem entrega:** uma vítima (Raul, Lídia ou Marina) é sorteada e morre fora de cena.
- **Caderno:** abas Fatos, Depoimentos e Hipóteses; selo «Conflita com outra peça» e Confrontar (contradiz, apoia, nada).
- **Orientação (spec 162):** painel de objetivo no topo (avança quando as peças sustentam a conclusão), dica após 3 ações sem pista nova, seção «Pessoas para procurar» no caderno, selo «Pista» em quem tem encaminhamento e assuntos filtrados aos moradores sugeridos, com «Mostrar todos os moradores». Os textos vêm de `guidance` em `data/dia1-texto.json` (contrato em `specs/162-orientacao-jogador-dia1/schema-guidance.md`).
- **Sessão:** "Exportar sessão" baixa `freyja-sessao-<semente>.json` (ações, pistas, entregas, resultado; sem dados pessoais).
- **Assuntos:** só a primeira pergunta gasta ação; reler é grátis. Moradores com assunto novo mostram um número no mapa e na lista.

Evidência da entrega: `specs/161-prototipo-dia1-playtest/evidencias/`.

## Dias 2 e 3

`?case=dia2` (A voz na escola) e `?case=dia3` (A mala no cais) usam as mesmas regras, com grafos `docs/design/grafo-pistas-dia2.json` e `dia3.json` e textos `data/dia2-texto.json` e `dia3-texto.json`. As opções de cada dia (possuído, vítimas, ações, lugar do lagarto) ficam em `options` no grafo. Gere com o mesmo `build-dia1.mjs`, trocando os três caminhos. `tests/dias2e3.content.test.mjs` cobra caminhos independentes, perda de vítima, mentiras desmentidas e folga para um erro.

Cada dia começa do zero e supõe que o anterior acabou em cura. Pistas com `new: true` são propostas de autoria.

## Assets e autoria

`assets/map.png` e `assets/characters-sheet.png` são cópias das duas referências existentes. Caminhos originais, dimensões, hashes e retângulos estão em `assets/manifest.json`. Os círculos são máscaras CSS do atlas; nenhum raster novo foi criado. Artur e Teresa seguem as associações do GDD. O adulto da extrema direita representa Ivo **provisoriamente**.

O pedido de Luana na chegada, a inscrição «a pedido», o aviso, o bilhete e as falas específicas são autoria proposta para este piloto. A revisão interna está em `Source/Narrative/mvp-arrival/reviews/narrative-review.md`; a avaliação do usuário permanece pendente. Observações registram o que foi visto ou escrito, sem transformar afirmações em verdade automática. Bilhete e fala de Ivo compartilham uma origem informacional.

## Evidências da entrega

- 19 testes automatizados aprovados; sete configurações de perdas e memória anterior verificadas.
- Dois percursos no navegador produziram as mesmas quatro evidências e a mesma conclusão.
- QA com mouse, teclado, reinício e perda de fontes, sem erros de Console na versão final.
- Capturas a 1366×768, 1920×1080 e 390×844 em `Source/Narrative/mvp-arrival/reviews/`.
- Comandos, resultados e limites: `reviews/checks.md` e `reviews/automated-checks.txt`.

Esta amostra valida somente a primeira investigação e a disponibilidade das fontes. Relógio, campanha com 30 moradores, possessões, vítimas, cura, festa e integração Unity ficam fora desta entrega. Os assets e pacotes de produção do Unity não foram alterados. A tarefa T030 aguarda avaliação da amostra pelo usuário.
