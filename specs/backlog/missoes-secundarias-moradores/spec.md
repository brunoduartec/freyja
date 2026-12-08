# Backlog — Pequenas missões dadas por moradores

**Registrada:** 08/12/2026 · **Estado:** ideia de design do usuário, ainda não aprovada como regra do GDD; sem numeração de spec, sem plano e sem implementação.

## Ideia do usuário

Ter várias missõezinhas curtas, que algum morador pede ao jogador, no espírito das tarefas paralelas de jogos de aventura em 3D. O primeiro exemplo é a missão do chapéu: uma das pistas está num papel dentro de um chapéu que acabou na cabeça de uma criança. A criança passa o dia brincando com ele. Um adulto comenta que tinha anotado algo de que não se lembra mais e que o papel estava no chapéu. O jogador reconhece o chapéu na criança e vai falar com ela. A criança só conta, ou entrega, o que está no papel depois que o jogador trouxer três caranguejos da praia.

## Primeira missão: o chapéu do Tomás

| Papel | Proposta | Por quê |
| --- | --- | --- |
| **Criança** | **Tomás Faria** (A2, 9 anos). | É o único menino criança do elenco (Bia tem 11 e Duda, 14). O GDD o descreve como brincalhão e literal, alguém que guarda detalhes como parte de uma brincadeira e joga bola no largo. Pedir caranguejos em troca combina com ele. |
| **Dono do chapéu** | **Joaquim Neves** (A1, 72 anos), a confirmar. | Trabalha nas mudas, ao sol, e o GDD diz que ele lembra bem dos fatos, mas precisa de ajuda para fixar datas. Anotar algo num papel e guardar no chapéu é um hábito plausível. Alternativa: Vítor Gomes (L3), pescador. |
| **Onde o chapéu aparece** | Na cabeça de Tomás, visível de longe no largo, enquanto ele brinca. | Segue a direção visual do GDD: objetos de pista fáceis de distinguir. O chapéu precisa de silhueta e cor próprias no modelo de Tomás. |
| **Caranguejos** | Três caranguejos na praia, coletados como itens da mochila. | Reaproveita a ideia de inventário e coletáveis (spec 065). O trecho exato da praia fica a definir no mapa. |

**Sequência proposta.**

1. O jogador vê Tomás de chapéu, grande demais para ele, brincando no largo. Nada indica ainda que há algo dentro.
2. Joaquim, numa conversa, comenta que tinha anotado uma coisa que viu, que não lembra mais o que era e que o papel ficou no chapéu. Diz que perdeu o chapéu ou que o emprestou.
3. O jogador liga o chapéu a Tomás e fala com ele. Tomás confirma que tem um papel e diz que só conta o que está escrito se o jogador trouxer três caranguejos da praia.
4. O jogador pega os caranguejos na praia e volta.
5. Tomás entrega o papel. O caderno registra a pista como observação de Joaquim, escrita por ele, e anota que chegou por Tomás.

**Teste da ideia:** um jogador que nunca ouviu falar da missão nota o chapéu, liga o comentário do adulto à criança sem ser levado direto até ela, conclui a troca em poucos minutos e entende de onde veio a pista no caderno.

## Princípios para as próximas missõezinhas

1. **Sempre começam num morador.** Um pedido, um comentário ou uma troca nascem da rotina e da personalidade descritas no GDD.
2. **São curtas.** Um pedido, um objetivo concreto e uma volta, com poucos minutos de jogo, para caber no prazo de uma possessão.
3. **Rendem algo que importa.** Uma pista, um depoimento, a confiança de alguém ou um motivo para contribuir com a festa. A recompensa reforça a investigação, não substitui o mistério.
4. **Nunca são a única porta para uma conclusão central.** O plano de missões já exige caminhos alternativos para cada conclusão. A pista do chapéu pode ser a rota mais divertida, mas não a única.
5. **Usam o mundo que já existe.** Praia, horta, cais, venda e poço, com coletáveis e diálogos que o projeto já tem em base.
6. **Mostram quem é o morador.** O pedido de Tomás mostra uma criança que brinca de negociar. A missão vale também pela caracterização.

## Divergências e decisões em aberto

- **Conteúdo do papel.** Falta escolher qual pista está escrita e a que missão principal ela se liga. Se o dono for Joaquim, a anotação pode se ligar à omissão dele (M06) ou às datas do caso de Celina (M04) em `Lore/plano_missoes.md`.
- **Dono do chapéu.** Joaquim é a sugestão; falta confirmar.
- **Como o chapéu chegou a Tomás.** Achado, emprestado ou pego de brincadeira. Isso muda o tom do comentário do adulto.
- **Possessão.** Falta decidir se a missão continua disponível quando Tomás, Joaquim ou outro envolvido estiver possuído, e se o pedido muda.
- **Praia.** O GDD não descreve uma praia no mapa. Falta escolher o trecho de costa e se os caranguejos fogem ou só precisam ser apanhados.
- **Quantas missões e quem dá.** Falta uma lista de outras missõezinhas, uma por casa ou por morador.

## Próximo passo

Quando o usuário aprovar a ideia, ela entra no GDD e no plano de missões como regra. Para implementar, abre-se uma spec numerada (maior número existente + 1) com o recorte jogável da missão do chapéu e os critérios de aceite.
