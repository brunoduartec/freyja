# Tarefas · 245

## Etapa 1 · Marmita

Aprovada pelo Bruno em 26/12.

Escrita sem Editor e validada na Unity 6000.3 em 26/12, já dentro da main.

- [x] Contorno do objeto anunciado na placa (`InteractionHighlight`): aviso, folha, rastro, marmita fria e itens a pegar.
- [x] Inventário com seleção, desenho grande, descrição (`InventoryCatalog`) e origem.
- [x] Luana entrega a marmita depois da pergunta sobre Helena, no dia 1, até as 15h. Ivo recebe e a põe nas pedras (`LunchErrand`).
- [x] Boia e carretéis fora da `Ilha_Principal`. Os desenhos ficam para a cena de demonstração.
- [x] Compilação fora da Unity contra os módulos da 2021.3: nenhum erro no código do jogo. Rodaram os testes de dicas e, em separado, as regras da marmita e do inventário.
- [x] Compila na 6000.3, sem erro novo no Console. Testes de Editor: 496 de 496.
- [x] Testes de Play Mode depois da junção: 82 de 82.
- [x] Contorno legível de dia e à noite, nas tábuas e no pé de cabra.
- [ ] Contorno na folha caída e com Nilo na frente.
- [x] Página do item na janela do Editor (867×413), com desenho, texto e origem.
- [ ] Página do item em 1280×720, 1920×1080 e 2560×1080. O texto parece claro demais em tela pequena.
- [x] Três caminhos da E01: marmita entregue, na mochila às 16h e nunca pedida. Recomeçar zera. Conserto: às 16h, o aviso do caderno cobria “Luana levou o almoço ela mesma.”
- [x] Pedir, ver na mochila e entregar só com controle virtual.
- [ ] O mesmo só com teclado.

## Etapa 1: diferença da spec

A E01 espera enquanto Nilo leva a marmita e por uma hora do jogo depois da entrega. Sem isso, ela começaria quando ele chegasse perto de Ivo, das 11h em diante, e tomaria o item na hora de entregar. Às 16h ela acontece de qualquer forma, e Luana leva a comida se Nilo não levou.

## Etapa 1: falas

- Nilo: “Quer que eu leve algo para ele?” Luana: “Leve o almoço. Está neste pano. Se eu for, ele diz que já vem e não vem.”
- Nilo: “Trouxe o almoço que a Luana mandou.” Ivo: “Obrigado. Deixe ali, nas pedras. Em casa, toda conversa é sobre o que falta preparar antes de eu ir. Aqui eu só preciso contar degrau.”
- Breno: “Leva logo esse almoço, antes que esfrie.”
- Próximo passo na marmita fria, se Nilo a levou: “Ivo não tocou no almoço que você levou. Pergunte a Luana.”

## Etapa 2 · Fruta

Aprovada em 26/12 e **substituída pela isca da [M02](../243-missoes-da-campanha/m02-o-caderno-aberto.md)**, que já estava na main: a fruta fica no chão, o lagarto vem comer e Nilo chega por trás. Duas frutas e duas regras para o mesmo lagarto se anulariam. Cestos, fuga de mãos vazias e fruta na palma da C05 saíram do código. O trabalho continua no commit `4b531459`.

- [x] Troca confirmada pelo Bruno em 26/12.

## Etapa 3 · Pé de cabra

Feita em 26/12 sobre a [M04](../243-missoes-da-campanha/m04-o-menino-das-estacoes.md), que já tinha a ferramenta na ruína e a boca fechada. **Aprovada pelo Bruno em 26/12.** [Capturas](pe-de-cabra.jpg)

- [x] As quatro tábuas da barricada saem uma a uma, a inclinada primeiro (`Source/Blender/Tabuas245` → `Resources/Missions/Mina_Tabuas.fbx`).
- [x] Um só estado (`MineMission.Close`) fecha tábuas, colisor, as duas passagens da encosta e a travessia dos moradores. A da ilhota segue livre. Por dentro também dá para soltar.
- [x] Lara e Breno paravam atrás das tábuas. O recuo agora sai da malha de navegação enquanto elas existem.
- [x] Sem a ferramenta: “Pregadas por fora. Preciso de uma alavanca.” O caderno diz o que falta, sem o lugar. Quem aponta a ruína é a dica de Lara.
- [x] Do dia 2 em diante, com a mina fechada e sem outra pista da M04, o caderno pede para ouvir Joaquim. Antes nada levava o jogador até lá.
- [x] Contorno nas tábuas e nos itens das missões da 243. Descrição do pé de cabra, da fruta e do chapéu.
- [x] Play Mode: teclado do começo ao fim; controle no dia 2, com a mina fechada, e abrindo por dentro. Aberta nos dias 2 e 3, sem duplicar, e fechada em partida nova. Dias virados por atalho.
- [x] Só Joaquim usa a rota da mina, e a agenda o mantém na ilhota. Ele vem à mesa pela cena, não andando.
- [x] Campanha até a festa e o quarto amanhecer depois da junção, em Play Mode. Foi por atalhos: lagarto posto no ombro, horas puladas, segredo de Joaquim marcado e mesa completada pelo F3.
- [ ] A mesma campanha a pé, sem atalhos. A corrida da 243 é de antes da junção.
- [x] Descrição dos demais itens da 243.

## Etapa 4 · Vara e garrafa

Feita em 26/12, com o texto do bilhete aprovado pelo Bruno. Aguarda ele jogar. [Capturas](vara-e-garrafa.jpg)

- [x] **Vara** (`FishingMission`): Vítor ou André empresta na segunda pergunta e recebe de volta depois da garrafa. Sem ela, o balde na ponta do píer diz o que falta.
- [x] **Pesca:** a boia treme de uma a três vezes antes de afundar. Quem puxa cedo recolhe a linha vazia, e quem demora espera de novo. O pôr do sol e as cenas esperam a linha sair da água.
- [x] **Garrafa:** cai nas tábuas com contorno, abre o bilhete e vira fato no caderno. Dá para reler pela bolsa. No epílogo o píer é só da travessia.
- [x] **Mostrar algo** (antes “Mostrar pista”): a conversa oferece também os itens da bolsa. Mostrar não entrega nem gasta. `ItemReactions` tem respostas próprias por item e pessoa, e uma fala de cada morador para o que ele não conhece. Vítor, André e Rosa viram depoimento ao ver o bilhete. André muda a resposta depois da cena do mesmo píer.
- [x] **Contorno na bolsa:** o item escolhido ganha a borda azul na lista, na página grande e em “Mostrar algo”.
- [x] Dicas de Lara e Breno para vara, pesca e bilhete, e próximo passo no caderno.
- [x] Play Mode do começo ao fim, com teclado (Vítor) e com controle (André), sem duplicar e zerando ao recomeçar. Garrafa e vara atravessam a virada do dia.
- [x] Bolsa legível em 1280×720, 1920×1080 e 2560×1080. Nome comprido encostava em “Examinar” e foi corrigido.
- [ ] Ouvir os sons da pesca, que reaproveitam os da travessia, e calibrar os tempos com gente jogando.

## Etapa 5 · Casas e contornos

Pedida pelo Bruno em 26/12. Aguarda ele jogar. [Capturas](casas-e-contornos.jpg)

- [x] **Contorno** em todo objeto de missão, uso, caranguejo e lagarto. O anunciado tem traço cheio, e até oito vizinhos a até 6 m têm um traço fraco. Pessoas e assentos ficam sem.
- [x] **Portas** (`HouseDoors`): as 17 entradas das 13 casas ficam fechadas. O morador abre, passa e ela fecha. Parado na frente, não abre.
- [x] **Nilo** (`HouseAccess`) só entra depois de conversar com alguém da casa, ou se todos dali morreram. Não passa atrás do dono. “Bater à porta” chama quem estiver dentro. Lara e Breno seguem a mesma regra.
- [x] **Itens nas casas** (`CampaignMission.Kept`): cunha de Ivo na mesa dos Neves (M01), ordem no cesto de Rosa (M06), chave da cisterna na mesa de Cecília (M08) e vara no suporte dos Gomes. A conversa continua entregando os quatro. Não se pega pela parede.
- [x] Play Mode: Nilo barrado nas 17 portas, moradores passando nos dois sentidos, os quatro itens e a campanha por atalhos até o epílogo.
- [ ] Bruno decidir se a casa continua aberta para sempre depois da primeira conversa.
