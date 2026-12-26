# 243 · Tarefas e validação

As dez missões estão jogáveis. O Bruno aprovou as fichas e as cinco decisões em 24/12 e pediu todas até o fim.

## M01 a M09 (24/12)

Cada linha foi jogada em Play Mode por roteiro automático, com Nilo posicionado perto de cada ponto, e repetida depois da fusão com a main. Os números são verificações certas.

- [x] **M04** · pé de cabra, tábuas, vagonete com desvios, registro de Celina e Joaquim: mina 21, vagonete 18, ilhota 9, bancada 2.
- [x] **M02** · fruta, isca, susto e lagarto na mão, comparação da folha com o registro: isca 27, susto 5, folha 6.
- [x] **M05** · três direções da voz, etiqueta riscada, tampas e cerco na calha: voz 23, cerco 11.
- [x] **M07** · barro claro, comportas com manivela, lagarto e acordo no atril: comportas 26, atril 12.
- [x] **M03** · três fotografias sobrepostas ao lugar, verso, pedra clara e recibo: 24.
- [x] **M06** · registros e bomba, ramal seco, segunda boca, papéis de dois furos e correção pública: bombas 34, papéis 25.
- [x] **M08** · três devoluções, lista corrigida, dez casas e dez lampiões com o vento: festa 55, luto 12, vento 15, lampiões 12.
- [x] **M01** · três pedras, cunha de Mauro e degrau firme: 33, com cada pedra errada ao menos uma vez.
- [x] **M09** · barco com inércia e corrente, Vítor na frente, doze pedras: travessia 13, encostar em cada pedra 17, pular pelo cais 6. Leva cerca de 23 s de remo.

## Juntas

- [x] Campanha com três curas até o fim: 29, com o relógio no dia certo a cada manhã. Com uma morte, as outras duas curas e a travessia: 20. Festa pendente no dia 3 encerra o jogo sem epílogo: 7. As curas e a preparação da festa entraram por atalho.
- [x] Teclado e controle, com dispositivos virtuais: embarcar, remar até o fim, abrir, corrigir e fechar a lista da mesa. Botões certos na tela para cada um.
- [x] Câmera real em todas as missões ([capturas](missoes.jpg)) e as seis telas de papel no Editor. Saíram daí quatro consertos: ícone branco no medidor da voz, linha sobre o rodapé no registro, recibo tapando o título e pedra da M01 roubando o botão da M05.
- [x] Testes de Editor: 478 de 478, já com a main dentro. Os novos, em `MissionRuleTests`, provam que comportas e bombas têm saída de qualquer estado, que cada pedra cabe em um só vão, que o caminho de Vítor não toca pedra e que as dez casas cobrem todos os moradores.
- [x] Os quatro dias de uma vez, sem atalhos, com um roteiro que anda pela ilha com o corpo de Nilo: 3,5 km, sem travar e sem empurrão. Curas às 9h24, 8h35 e 8h49; convites prontos às 11h20 e os dez lampiões às 16h35 do dia 3. De hora em hora, todos os moradores estavam ao alcance. O roteiro anda sem hesitar e sabe o caminho: falta o tempo de quem joga.
- [x] Voz, furos do papel, foto erguida e atril do cais com teclado e controle virtuais. As 27 provas de missão foram refeitas em 24/12 com o botão que aparece na tela.
- [x] Seis consertos dessas corridas: Helena ficava presa no barranco quando se pulava a cena do casaco; Nilo voltava na beira do píer e caía no mar depois do "lado a lado"; o aviso tomava o botão do atril; a mesa das fotos ficava atrás de porta fechada; na mesa nova, as fotos tomavam a conversa com Amélia; e as falas que indicavam a mesa antiga.
- [ ] Ouvir os sons, sintetizados por `Source/Audio/missoes.py`, e a direção da voz com fone.
- [ ] Calibrar susto do lagarto, folga das fotos, tempo da chama e peso do barco.

**Refazer** · `Source/Blender/Missoes243/missoes.py` e `Source/Audio/missoes.py`. Depois, menu `Freyja/Missões/Montar objetos`. As fotografias saem de `Freyja/Missões/Refazer fotos antigas`, em Play Mode.

## Caranguejos (23/12)

- [x] Fauna da costa: nove caranguejos na areia seca a leste do cais, com ciclo próprio e fases alternadas (`CrabCycle`, `ShoreCrab`, `CrabColony`).
- [x] Rotina: a exceção `world_caranguejos_tomas` leva Tomás à praia das 6h às 19h. Lá, `CrabChaser` corre de um caranguejo a outro, com o chapéu na cabeça.
- [x] Desafio: regras em `CrabChallenge`, valores em `Resources/CrabHunt.asset`, contador e cronômetro em `CrabCounter`, música própria.
- [x] Troca: chapéu no inventário uma vez, botão "Examinar", planta no caderno uma vez e "Mina" no mapa depois disso.
- [x] Play Mode do aceite, com roteiro automático: 46 de 46 verificações em 23/12, e troca completa repetida em 24/12. Cobre ciclo da fauna, rotina, pausa, tempo esgotado com 4/5, nova tentativa, quinta captura, troca, planta única e dia seguinte. O roteiro posicionou Nilo ao lado dos caranguejos.
- [x] Câmera real: [capturas](caranguejos.jpg). Os montinhos sumiam na areia e foram escurecidos.
- [x] Console: nenhum erro da missão. Restam mensagens do pacote UnityGLTF e da busca do Editor.
- [x] Do aceite à entrega com teclado e com controle virtuais, correndo a pé: os cinco em 4 a 13 s, com 27 a 36 s de sobra.
- [ ] Ajustar os 40 s com gente jogando. Pelo roteiro, estão folgados.
- [ ] Ouvir a música da corrida e os sons de captura.

**Refazer** · Fontes em `Source/Blender/Chapeu243/` e `Source/Audio/caranguejos.py`. Depois, menu `Freyja/Caranguejos/Montar`.
