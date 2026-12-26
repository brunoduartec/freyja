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
- [ ] Bateria de testes de Play Mode depois da junção.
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

- [ ] Bruno confirma a troca ou pede algo da versão dos cestos, como a fruta também nos dias 2 e 3.

## Etapa 3 · Pé de cabra

Feita em 26/12 sobre a [M04](../243-missoes-da-campanha/m04-o-menino-das-estacoes.md), que já tinha a ferramenta na ruína e a boca fechada. **Aguarda avaliação do Bruno.** [Capturas](pe-de-cabra.jpg)

- [x] As quatro tábuas da barricada saem uma a uma, a inclinada primeiro (`Source/Blender/Tabuas245` → `Resources/Missions/Mina_Tabuas.fbx`).
- [x] Um só estado (`MineMission.Close`) fecha tábuas, colisor, as duas passagens da encosta e a travessia dos moradores. A da ilhota segue livre. Por dentro também dá para soltar.
- [x] Lara e Breno paravam atrás das tábuas. O recuo agora sai da malha de navegação enquanto elas existem.
- [x] Sem a ferramenta: “Pregadas por fora. Preciso de uma alavanca.” O caderno diz o que falta, sem o lugar. Quem aponta a ruína é a dica de Lara.
- [x] Do dia 2 em diante, com a mina fechada e sem outra pista da M04, o caderno pede para ouvir Joaquim. Antes nada levava o jogador até lá.
- [x] Contorno nas tábuas e nos itens das missões da 243. Descrição do pé de cabra, da fruta e do chapéu.
- [x] Play Mode: teclado do começo ao fim; controle no dia 2, com a mina fechada, e abrindo por dentro. Aberta nos dias 2 e 3, sem duplicar, e fechada em partida nova. Dias virados por atalho.
- [x] Só Joaquim usa a rota da mina, e a agenda o mantém na ilhota. Ele vem à mesa pela cena, não andando.
- [ ] Campanha a pé até a festa depois da junção. A corrida dos quatro dias da 243 é de antes dela.
- [ ] Descrição dos demais itens da 243, que hoje mostram só desenho, nome e origem.

## Etapa 4 · Vara e garrafa

Aguarda aprovação.
