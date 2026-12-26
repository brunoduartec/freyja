# Tarefas · 245

## Etapa 1 · Marmita

Aprovada pelo Bruno em 26/12.

Código escrito em 26/12 numa sessão sem Editor. **Falta validar na Unity.**

- [x] Contorno do objeto anunciado na placa (`InteractionHighlight`): aviso, folha, rastro, marmita fria e itens a pegar.
- [x] Inventário com seleção, desenho grande, descrição (`InventoryCatalog`) e origem.
- [x] Luana entrega a marmita depois da pergunta sobre Helena, no dia 1, até as 15h. Ivo recebe e a põe nas pedras (`LunchErrand`).
- [x] Boia e carretéis fora da `Ilha_Principal`. Os desenhos ficam para a cena de demonstração.
- [x] Compilação fora da Unity contra os módulos da 2021.3: nenhum erro no código do jogo. Rodaram os testes de dicas e, em separado, as regras da marmita e do inventário.
- [ ] Compilar na 6000.3, Console limpo e testes de Editor e Play Mode.
- [ ] Contorno legível de dia e à noite, inclusive na folha caída e com Nilo na frente.
- [ ] Página do item em 1280×720, 1920×1080 e 2560×1080.
- [ ] Três caminhos da E01: marmita entregue, na mochila às 16h e nunca pedida.
- [ ] Pegar, examinar e entregar só com teclado e só com controle.

## Etapa 1: diferença da spec

A E01 espera enquanto Nilo leva a marmita e por uma hora do jogo depois da entrega. Sem isso, ela começaria quando ele chegasse perto de Ivo, das 11h em diante, e tomaria o item na hora de entregar. Às 16h ela acontece de qualquer forma, e Luana leva a comida se Nilo não levou.

## Etapa 1: falas

- Nilo: “Quer que eu leve algo para ele?” Luana: “Leve o almoço. Está neste pano. Se eu for, ele diz que já vem e não vem.”
- Nilo: “Trouxe o almoço que a Luana mandou.” Ivo: “Obrigado. Deixe ali, nas pedras. Em casa, toda conversa é sobre o que falta preparar antes de eu ir. Aqui eu só preciso contar degrau.”
- Breno: “Leva logo esse almoço, antes que esfrie.”
- Próximo passo na marmita fria, se Nilo a levou: “Ivo não tocou no almoço que você levou. Pergunte a Luana.”

## Etapa 2 · Fruta

Aprovada pelo Bruno em 26/12.

Código e modelos escritos em 26/12 numa sessão sem Editor. **Falta validar na Unity.**

- [x] Fruta e cesto (`Source/Blender/Fruta245`), com a casca da fruta mordida do rastro.
- [x] Dois cestos que não acabam (`LizardBait`): junto à casa dos Neves, a oeste da porta, e na venda, entre a porta e a banca. Uma fruta por vez.
- [x] De mãos vazias, o lagarto corre para o outro lado do canteiro e o caderno anota o próximo passo. Com a fruta, a ação vira “Dar a fruta ao lagarto”.
- [x] A fruta só é gasta quando ele sobe. Depois de uma entrega errada ou do pôr do sol, é preciso outra. Vale nos três dias.
- [x] Na C05, Nilo oferece a fruta na palma e ela some quando o lagarto chega à mão.
- [x] Compilação fora da Unity (módulos da 2021.3) sem erro no código do jogo. Rodaram os testes de dicas e, em separado, a regra dos cestos.
- [ ] Compilar na 6000.3, Console limpo e testes de Editor (`LizardBaitTests`, `CompanionHintsTests`).
- [ ] Os dois cestos assentados no chão, sem atravessar parede, degrau ou banca. As posições foram calculadas pela cena, não vistas.
- [ ] Fuga: o lagarto não sai da horta, volta ao passo normal e pode ser alcançado de novo.
- [ ] C05: a fruta assenta na palma e some no momento certo.
- [ ] Dias 2 e 3, na cisterna e na parte úmida, com a fruta da venda.
- [ ] Teclado e controle.

**Tempo.** No dia 1 o cesto fica a 3 m do lagarto. Nos dias 2 e 3, ir à venda e voltar custa cerca de 30 s andando, ou 20 minutos do jogo. É estimativa por distância. A nova tentativa no dia 1 continua cabendo.

**Fuga.** Ele foge quando Nilo tenta pegá-lo, não quando só chega perto. Assim quem conversa com Caio não o espanta sem querer.

**Textos novos**

- Aviso: “O lagarto fugiu das suas mãos vazias.”
- Próximo passo: “O lagarto foge de mãos vazias. Leve algo para ele comer.”
- Depois da entrega errada: “O lagarto voltou à horta de Mauro. Volte com outra fruta, durante o dia.”
- Breno: “Leva uma fruta. Tem cesto na horta do Mauro e na venda.” · “Está na horta do Mauro. Chega perto e dá a fruta.” · “O lagarto voltou para a horta. Vai querer outra fruta.”

## Etapa 3 · Pé de cabra

Autorizada em 26/12 e **em andamento**. Só os desenhos estão prontos. Nenhum código foi escrito.

- [x] Barricada separada em quatro tábuas (`Source/Blender/Tabuas245` → `Mina_Tabuas.fbx`) e ícone `InventoryCrowbar.png`. Vistos em render, fora da Unity.
- [ ] Pé de cabra para pegar entre as ferramentas da ruína, com texto em `InventoryCatalog`.
- [ ] Barricada ativa no começo: fecha as duas passagens da encosta e a travessia dos moradores (`IslandWaypointWalker.TryMineRoute`).
- [ ] “Arrancar as tábuas” com a ferramenta e “Examinar as tábuas” sem ela. As tábuas não voltam e a ferramenta fica na mochila.
- [ ] Dicas de Lara e Breno, insistindo a partir do dia 2, e próximo passo no caderno.
- [ ] Testes, compilação, Console e Play Mode.

**Agendas.** A de Joaquim o mantém na ilhota o dia inteiro. Falta conferir os outros moradores e a cena da mesa.
