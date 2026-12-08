# Protocolo de playtest · Dia 1 (spec 161)

Meta do gate (Fase 1): **pelo menos 3 de 5 testadores resolvem o Dia 1 por duas rotas distintas e descrevem o raciocínio.** Com menos de 5 pessoas, registre o tamanho da amostra e não declare o gate aprovado.

## Preparação (condutor)

1. Na raiz do repositório: `python3 -m http.server 8009 --directory Tools/MysteryWeb`.
2. Abra `http://localhost:8009/?case=dia1&seed=N`, com uma semente diferente por testador (anote-a na planilha).
3. Tenha papel ou documento para anotações. Não use gravação sem consentimento.

## Consentimento (ler em voz alta)

"Você vai testar um protótipo de jogo. Quero avaliar o jogo, não você. Não há resposta errada. Vou anotar o que você fizer e disser, sem seu nome. O arquivo de sessão que o jogo exporta não contém dados pessoais. Você pode parar a qualquer momento." Registre o aceite verbal (sim/não) na planilha.

## Instrução inicial (sem spoiler)

"Você chega a uma ilha com sua família. Algo está errado com alguém. Você tem até o fim da tarde, medido em ações. Conversar e examinar lugares gasta ação; ler o caderno não gasta. Fale em voz alta o que está pensando, o que espera e o que o confunde." Não explique possessão, lagarta, mentira ou cura. Não responda a "o que faço?"; devolva "o que você acha que pode fazer?". Intervenha só em travamento técnico.

## Durante a sessão

- Peça para **pensar em voz alta**. Anote: pistas que o testador cita, hipóteses, quando "teve certeza", quando duvidou de alguém, erros de interface.
- Tempo máximo: 40 minutos. Ao fim (cura, morte ou desistência), exporte a sessão ("Exportar sessão") e guarde o JSON com a semente.
- Se o jogo acabar em morte, ofereça uma segunda rodada com **outra semente** e registre separadamente. A segunda rodada mede aprendizado, não primeiro contato.

## Questionário final (8 perguntas e 2 sobre orientação)

1. Em uma frase: o que estava acontecendo na ilha?
2. Quem estava possuído e como você soube? Quais pistas usou?
3. Alguém mentiu ou errou de boa-fé? Quem, e como percebeu? (fato observado × depoimento)
4. Você chegou à conclusão por outro caminho possível? Qual?
5. Você acusou com prova ou por chute? Quantas vezes errou a entrega?
6. Em que momento teve certeza? Houve algum momento de frustração ou de tédio?
7. O caderno ajudou a separar o que viu do que ouviu? O que faltou nele?
8. Você jogaria o Dia 2? Por quê?
9. (Orientação, spec 162) Você sabia a quem procurar nos primeiros 5 minutos? Em que momento deixou de saber o que fazer? O objetivo no topo e os selos «Pista» ajudaram, atrapalharam ou foram ignorados?
10. Alguma sugestão pareceu entregar a resposta? Qual?

Durante a sessão, anote também o **primeiro ponto em que o testador não soube o que fazer** (minuto e tela), se ele abriu «Mostrar todos os moradores» e se seguiu ou ignorou os encaminhamentos.

Perguntas extras de mecânica (`docs/design/mecanica-conclusao.md` §8) já estão cobertas pelas 3, 5 e 6.

## Planilha de resultados (uma linha por testador)

| Testador | Semente | Consent. | Resolveu? | Rotas (conclusões e pistas) | Ações usadas | Entregas erradas | Chute ou sustentada | Citou fato/depoimento/hipótese? | Pistas nunca encontradas | Problemas de texto | Problemas de regra | Problemas de UI | Primeiro ponto de dúvida | Sabia a quem procurar (5 min)? | Seguiu encaminhamentos? | Observações |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|

Como preencher: "Rotas" lista cada conclusão (C1 a C7 do grafo) com as peças que o testador usou; duas rotas distintas = peças com origens diferentes (ver `docs/design/grafo-pistas-dia1.md`). Para "Pistas nunca encontradas", compare as evidências do JSON da sessão com as 28 do grafo. Separe problema de **texto** (fala fraca, confusa) de problema de **regra** (relógio, custo, acusação), como pede a spec.

## Após cada sessão

Transcreva a linha na planilha de `docs/playtest/relatorio-dia1.md` no mesmo dia e guarde o JSON da sessão fora do Git ou em `docs/playtest/sessoes/` (sem nomes).
