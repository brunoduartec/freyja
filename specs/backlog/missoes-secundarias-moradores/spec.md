# Backlog — Pequenas missões dadas por moradores

**Registrada:** 08/12/2026 · **Estado:** ideia de design do usuário, ainda não aprovada como regra do GDD; sem numeração de spec, sem plano e sem implementação.

## Ideia do usuário

Ter várias missõezinhas curtas, que algum morador pede ao jogador, no espírito das tarefas paralelas de jogos de aventura em 3D. Os exemplos, descritos abaixo, são o chapéu, o pão e a horta, a garrafa boiando e uma missão maior, a da ilhota. Logo depois vem a estrutura que liga todas elas. Na missão do chapéu, uma das pistas está num papel dentro de um chapéu que acabou na cabeça de uma criança. A criança passa o dia brincando com ele. Um adulto comenta que tinha anotado algo de que não se lembra mais e que o papel estava no chapéu. O jogador reconhece o chapéu na criança e vai falar com ela. A criança só conta, ou entrega, o que está no papel depois que o jogador trouxer três caranguejos da praia.

## Primeira missão: o chapéu do Tomás

| Papel | Proposta | Por quê |
| --- | --- | --- |
| **Criança** | **Tomás Faria** (A2, 9 anos). | É o único menino criança do elenco (Bia tem 11 e Duda, 14). O GDD o descreve como brincalhão e literal, alguém que guarda detalhes como parte de uma brincadeira e joga bola no largo. Pedir caranguejos em troca combina com ele. |
| **Dono do chapéu** | **Vítor Gomes** (L3, 65 anos, pescador). Decisão do usuário em 08/12/2026. | Passa o dia no mar e conhece a costa, então é natural que tenha notado a entrada da mina. É taciturno e só se abre com quem confia nele, por isso o papel esquecido vira um bom motivo para conversar. Ele também é quem dá a vara de pescar na missão da garrafa. |
| **Onde o chapéu aparece** | Na cabeça de Tomás, visível de longe no largo, enquanto ele brinca. | Segue a direção visual do GDD: objetos de pista fáceis de distinguir. O chapéu precisa de silhueta e cor próprias no modelo de Tomás. |
| **Caranguejos** | Três caranguejos na faixa de areia ao lado do cais, coletados como itens da mochila. Decisão do usuário em 08/12/2026. | Fica perto do começo do jogo e reaproveita a ideia de inventário e coletáveis (spec 065). |

**Sequência proposta.**

1. O jogador vê Tomás de chapéu, grande demais para ele, brincando no largo. Nada indica ainda que há algo dentro.
2. Vítor, numa conversa, comenta que tinha anotado uma coisa que viu, que não lembra mais o que era e que o papel ficou no chapéu. Diz que perdeu o chapéu ou que o emprestou.
3. O jogador liga o chapéu a Tomás e fala com ele. Tomás confirma que tem um papel e diz que só conta o que está escrito se o jogador trouxer três caranguejos da praia.
4. O jogador vai à praia ao lado do cais. De vez em quando, um caranguejo sai de um buraquinho na areia e logo volta para dentro. O jogador precisa correr para pegá-lo antes que ele se esconda. Depois de três, volta para Tomás.
5. Tomás entrega o papel. O caderno registra a pista como observação de Vítor, escrita por ele, e anota que chegou por Tomás. O papel diz onde fica a entrada da mina que leva à ilhota (decisão do usuário em 08/12/2026).

**Teste da ideia:** um jogador que nunca ouviu falar da missão nota o chapéu, liga o comentário do adulto à criança sem ser levado direto até ela, conclui a troca em poucos minutos e entende de onde veio a pista no caderno.

## Segunda missão: o pão de cada manhã

Ideia do usuário em 08/12/2026: uma família que faz pão não tem tempo de conversar porque precisa entregar as fornadas. Essas pessoas têm uma informação. Se o jogador ajudar a deixar o pão na frente das casas cedo e a tempo, elas conversam.

| Papel | Proposta | Por quê |
| --- | --- | --- |
| **Família** | **Os Nogueira** (L1): Joana faz o pão, Bento cuida da venda e Rita ajuda no balcão. | São a única família do pão no GDD. |
| **Quem pede ajuda** | **Joana Nogueira** (48 anos). | O GDD diz que ela oferece uma tarefa simples a quem chega agitado, para dar tempo à conversa. O pedido nasce do jeito dela. |
| **Quem tem a informação** | Joana ou **Rita**, a confirmar. | Rita lembra quem estava no balcão e o que ouviu ao anotar pedidos, e gosta de quem leva suas observações a sério. Pode contar enquanto entregam juntos. |
| **Bento** | Fica na venda. | No plano de missões, Bento quer os visitantes fora da ilha. Ajudar a família não precisa mudar a opinião dele, o que mantém a tensão. |

**Sequência proposta.**

1. De manhã cedo, o jogador procura Joana. Ela diz que não tem tempo de conversar antes de terminar as entregas.
2. Ela propõe: se o jogador ajudar a deixar o pão na frente das casas a tempo, depois ela conversa.
3. O jogador leva cestos ou pacotes até algumas portas, numa ordem livre, antes de um horário que aparece no relógio, por exemplo antes de os moradores saírem para o trabalho.
4. Terminada a rota, Joana ou Rita conta a informação. Se o jogador atrasar, a família termina sozinha, mas a conversa fica para outra manhã, sem perder a pista.

**Teste da ideia:** o jogador entende o pedido e o limite de tempo sem explicação extra, completa a rota numa manhã e percebe que a conversa depois da entrega rendeu algo para o caderno.

**Ganho extra:** a rota passa pela porta de várias casas cedo. Isso apresenta o mapa das casas e as rotinas da manhã, e o jogador pode notar algo diferente numa delas.

## Terceira missão: ajudar a plantar na horta

Ideia do usuário em 08/12/2026: um morador que vive ocupado na plantação nunca consegue conversar. O jogador oferece ajuda e planta um pouco com ele. Com o trabalho adiantado, o morador tem tempo, o jogador participa da vida da vila, ganha confiança e recebe uma dica.

| Papel | Proposta | Por quê |
| --- | --- | --- |
| **Quem planta** | **Mauro Neves** (A1, 43 anos), nas hortas da encosta. | O GDD diz que ele mantém as hortas, aceita trabalho extra para poupar a família e foge de conflito. É alguém que nunca para para conversar. |
| **Família por perto** | Joaquim (mudas e sementes) e Duda (ajuda a colher). | Plantar com Mauro pode render também uma fala de Joaquim ou uma provocação de Duda. |
| **Onde** | As hortas atrás da vila, na rota dos fundos. | A horta já aparece no plano de missões, como indicação para achar a lagarta na M02, e há props de horta na spec 144. |

**Sequência proposta.**

1. O jogador tenta falar com Mauro, que responde curto e continua trabalhando.
2. O jogador se oferece para ajudar. Mauro aceita e mostra o que fazer.
3. O jogador planta algumas mudas num canteiro. É uma ação simples e repetida, que deve ser agradável e curta.
4. Com o canteiro pronto, Mauro descansa e conversa. Dá uma dica e passa a tratar o jogador com mais confiança.

**Teste da ideia:** o jogador entende sem explicação que ajudar abre a conversa, termina o plantio em poucos minutos e sai com uma dica e uma mudança visível no jeito de Mauro falar com ele.

## Missão maior: a ilhota, o mirante e a mina

Ideia do usuário em 08/12/2026. É maior e mais difícil que as outras e se estende por mais de um dia. Um morador sugere ir ao mirante porque lá dá para ver algo interessante. No mirante há um binóculo. Por ele, o jogador vê uma ilhota no meio do mar com uma casinha e uma pessoa. Não há como chegar lá de barco nem a pé. No mirante também há uma dica de como chegar. Um dia, o jogador acha a entrada de uma mina antiga e fechada, que passa por baixo do mar até a ilhota. Lá ele conversa com quem mora na casinha.

O usuário sugeriu que essa pessoa seja **o idoso que conheceu a bruxa**. Ele passaria a morar na ilhota, e não numa casa afastada da vila. De vez em quando, atravessaria a mina para ir à vila, mas passaria a maior parte do tempo na ilhota. **Decisão do usuário (08/12/2026):** o idoso mora na ilhota, numa casa dele.

**Sequência proposta.**

1. Um morador indica o mirante. O jogador sobe e encontra o binóculo.
2. Pelo binóculo, vê a ilhota, a casinha e a pessoa. Perto do binóculo há uma dica sobre o caminho, como uma placa antiga da mineração, um desenho ou um nome gravado.
3. O jogador fica com a pergunta "como chego lá?" anotada no caderno, sem prazo.
4. Em outro momento, descobre onde fica a entrada da mina. A fonte principal é o papel no chapéu de Tomás, que diz o lugar (decisão do usuário em 08/12/2026). Como o idoso guarda o segredo da festa, deve existir outro caminho até ele, para que o mistério não dependa só dessa missão.
5. Atravessa o túnel por baixo do mar e chega à ilhota.
6. Conversa com o idoso. Por ser a fonte protegida do segredo da festa, essa visita pode render a revelação central, ou parte dela.

**Por que funciona.** A ilhota explica de forma visual por que o idoso vive isolado e é visto como louco. Também explica por que a vila quase não o encontra. A mina pode ainda guardar pistas da história da ilha. A cena do binóculo cria uma meta visível desde cedo, e a descoberta da entrada vem depois, como recompensa pela exploração.

### O que muda no GDD

| Tema | GDD atual | Com a proposta |
| --- | --- | --- |
| **Mirante** | Já existe no texto: "o mirante fica na crista norte". Ainda não foi montado na cena. | Passa a ser lugar de missão, com binóculo e vista para a ilhota. Precisa entrar no mapa jogável. |
| **Casa do idoso** | Ele "vive sozinho em uma casa pequena e afastada, entre as 12 moradias da ilha". A posição da casa afastada está em "Decisões em aberto". | Decidido pelo usuário em 08/12/2026: a casa dele fica na ilhota. Com isso, é preciso revisar todas as famílias e casas da ilha principal para ver se falta ou sobra casa (tarefa aberta). |
| **Mapa** | Ilha de cerca de 260 × 180 m. Não tem ilhota nem mina. | Acrescenta uma ilhota visível do mirante, uma mina antiga com entrada na ilha e um túnel sob o mar. |
| **Contagem da maldição** | Mais de 30 pessoas "em terra" disparam a possessão. O idoso conta entre os 30 e nunca é possuído. | Decidido pelo usuário em 08/12/2026: a ilha e a ilhota formam um pequeno arquipélago, bem próximas, e quem está na ilhota conta como em terra. O total de 30 e a regra não mudam. |
| **Identidade do idoso** | Em aberto no GDD. O plano de missões faz Joaquim revelar a condição a sós. | Decidido pelo usuário em 08/12/2026: o idoso é **Joaquim Neves**. Ele não mora com a família, que pode comentar que o avô sumiu. O GDD foi ajustado: Joaquim saiu da casa A1 e foi para a ilhota. |
| **Acesso ao segredo** | O plano de missões pede três caminhos até o idoso. | A mina é um desses caminhos. Os outros podem ser encontros quando ele vem à vila pela mina, para que a revelação não dependa só de achar a entrada. |

### Decisões em aberto da missão

- Quem indica o mirante. A entrada da mina fica na ruína da encosta, e o papel do chapéu de Tomás revela esse lugar (decisões do usuário em 08/12/2026).
- O que é a dica no mirante. Como o papel do chapéu já indica a entrada, a dica do mirante pode só confirmar que existe um caminho por baixo, como uma placa antiga da mineração, ou ser um segundo caminho até a entrada.
- Se o túnel tem algum obstáculo ou condição, como maré, escuro ou uma lanterna emprestada por um morador, ou se é só uma travessia atmosférica.
- Se há relação entre a mina e a bruxa ou a maldição.
- Em que momento da campanha a ilhota fica acessível e se a visita é obrigatória para a festa.

## Missão da garrafa boiando

Ideia do usuário em 08/12/2026. Um morador comenta, como quem não quer nada, que viu uma garrafa boiando de um lado da ilha. O jogador vai lá e vê a garrafa, mas não consegue pegá-la. Mais tarde, alguém lhe dá uma vara de pescar. Com ela, o jogador volta, pesca a garrafa e encontra uma dica dentro.

| Papel | Proposta | Por quê |
| --- | --- | --- |
| **Quem comenta** | Qualquer morador que passe pela costa. Uma boa opção é **André Gomes**, que limpa o pescado no galpão. Outra é **Bia Pires**, que desenha os barcos da enseada. | O comentário precisa parecer casual. |
| **Quem dá a vara** | **Vítor Gomes** (L3), pescador. | O GDD diz que ele só se abre com quem ganha sua confiança. Dar a vara pode ser o sinal disso, e a vara pode ser a recompensa de uma missão de ajudar no trabalho, como as do pão e da horta. |
| **Onde** | Num trecho da costa longe do píer, a definir. | Leva o jogador a um canto da ilha que ele talvez não visitasse. |

**Mecânica de pesca.** É um sistema novo e é a parte mais cara da ideia. Proposta de começo: uma pesca simples, com lançar, esperar e puxar no momento certo, e com a garrafa como alvo fixo. Peixes comuns e outras recompensas ficam para depois. Já existe uma atividade `fish` no catálogo de agendas dos moradores (spec 096), mas ela é uma animação de NPC, não um sistema que o jogador controla.

## A estrutura das missões: falas que viram pendências

O usuário descreveu como todas essas missões se encaixam no jogo. A missão principal é descobrir o mistério. As missões menores ajudam a achar pistas. Elas nascem do que os moradores falam: quase toda fala casual é uma pequena dica, e o jogador precisa ficar atento. Um comentário como "vi uma garrafa ali do lado" abre uma pendência. O jogador pode não conseguir resolvê-la na hora, porque falta um item, como a vara, ou uma pessoa, um lugar ou um horário. A pendência fica aberta até que ele consiga.

**Proposta de regras.**

1. **O caderno guarda as pendências.** O GDD e o plano de missões já dizem que o caderno guarda perguntas e quem disse cada coisa. Uma pendência é uma pergunta com origem, como "André viu uma garrafa boiando na costa leste".
2. **A fala abre a pendência, não um aviso de missão.** O jogo registra o que foi dito, sem dar marcador nem recompensa anunciada, para manter o clima de investigação. **Decisão do usuário (08/12/2026):** a pendência entra no caderno sozinha, sem o jogador precisar anotar.
3. **Pode faltar uma condição.** Um item, a confiança de alguém, um horário ou um lugar ainda fechado. Quando a condição chega, o jogador deve conseguir lembrar da pendência pelo caderno.
4. **Missões se encadeiam.** Uma missão pode render o item ou a confiança que destrava outra. Por exemplo, a horta rende a confiança, a confiança rende a vara e a vara rende a garrafa.
5. **O mistério não fica refém.** Vale o princípio 4 abaixo: nenhuma conclusão central depende só de uma pendência.

## Mais oito missõezinhas (aprovadas em 08/12/2026)

Propostas na conversa e aprovadas pelo usuário em 08/12/2026. Cada uma começa numa fala casual que abre uma pendência no caderno e rende uma pista ou a confiança do morador. Os lugares são os da planta nova do mapa (v3).

| # | Missão | Quem e onde | Fala que abre | O que o jogador faz | O que rende |
| --- | --- | --- | --- | --- | --- |
| 1 | A galinha fugida | Dalva Seixas, galinheiro e mata leste | "Uma galinha fugiu para o mato." | Acha a galinha na mata e a leva de volta. | Dalva conta um boato e depois volta para corrigi-lo, o que ensina a diferença entre boato e fato. |
| 2 | A lanterna da Nina | Nina Marçal, oficina | Ela consertaria uma lanterna velha se tivesse uma peça, mas Raul não empresta as ferramentas. | Consegue a peça no galpão ou acha madeira trazida pelo mar na praia. | Uma lanterna que serve para atravessar o túnel escuro da mina. Liga a oficina à missão da ilhota. |
| 3 | Os desenhos da Bia | Bia Pires, vila e cais | "O vento levou meus desenhos." | Acha três folhas espalhadas pela vila. | Um desenho mostra um barco ou uma pessoa no cais numa hora em que ninguém deveria estar lá. |
| 4 | O livro que não voltou | Teresa Faria, salão comunitário | Alguém nunca devolveu um livro da troca. | Descobre com quem está o livro e o devolve. | Dentro há uma foto ou anotação antiga ligada à bruxa ou a alguém que partiu. |
| 5 | A calha entupida | Osvaldo Seixas, cisterna | A calha entupiu e ele não sobe mais lá. | Sobe e tira as folhas e o ninho. | Osvaldo, que fala pouco, conta um barulho estranho que ouviu à noite. Segue o padrão de ajudar no trabalho. |
| 6 | As luzes antes da noite | Marina Costa, cais e largo | No fim da tarde, não vai dar tempo de acender todos os lampiões. | Acende os lampiões correndo contra o pôr do sol. | Marina conta quem anda pela vila à noite. Liga-se à vida noturna. |
| 7 | O remédio de Helena | Inês Costa, Casa Batista | Inês esqueceu de levar algo para Helena e está presa num atendimento. | Faz a entrega na casa dos Batista. | Inês não revela segredos, mas a visita aproxima o jogador da família de Ivo, que passa a confiar nele. |
| 8 | O esconderijo das crianças | Duda, Tomás e Bia, mata leste (segredo D) | Tomás deixa escapar que eles têm um lugar secreto. | Duda só deixa entrar se o jogador passar num teste das crianças, como achar o esconderijo sozinho seguindo dicas. | As coisas que as crianças viram e não contaram aos adultos. |

**Pendências destas missões:** o conteúdo exato de cada pista, a ordem em que ficam disponíveis, como cada uma reage a uma possessão ativa e o teste exato das crianças.

## Um padrão: ajudar no trabalho para ganhar tempo e confiança

As missões do pão e da horta têm a mesma forma. O morador está ocupado demais para conversar, o jogador ajuda no trabalho do dia e, em troca, ganha tempo de conversa e a confiança da pessoa. Esse padrão serve para outros moradores, usando as rotinas do GDD: remendar redes com Rosa, carregar água com Osvaldo ou recolher ovos com Dalva. O jogador conhece a vila fazendo parte dela, e isso combina com a festa, que depende de cada morador querer contribuir.

## Princípios para as próximas missõezinhas

1. **Sempre começam num morador.** Um pedido, um comentário ou uma troca nascem da rotina e da personalidade descritas no GDD.
2. **São curtas.** Um pedido, um objetivo concreto e uma volta, com poucos minutos de jogo, para caber no prazo de uma possessão.
3. **Rendem algo que importa.** Uma pista, um depoimento, a confiança de alguém ou um motivo para contribuir com a festa. A recompensa reforça a investigação, não substitui o mistério.
4. **Nunca são a única porta para uma conclusão central.** O plano de missões já exige caminhos alternativos para cada conclusão. A pista do chapéu pode ser a rota mais divertida, mas não a única.
5. **Usam o mundo que já existe.** Praia, horta, cais, venda e poço, com coletáveis e diálogos que o projeto já tem em base.
6. **Mostram quem é o morador.** O pedido de Tomás mostra uma criança que brinca de negociar. A missão vale também pela caracterização.

## Divergências e decisões em aberto

- **Conteúdo do papel.** Decidido pelo usuário em 08/12/2026: o papel diz onde fica a entrada da mina que leva à ilhota. Assim, a missão do chapéu se liga à missão da ilhota. Falta decidir como o dono do chapéu sabia da entrada.
- **Como Vítor sabia da entrada.** Decidido pelo usuário em 08/12/2026: Vítor sabe onde Joaquim está e deixou anotado como chegar, mas Joaquim pediu que ele não fosse lá. Falta decidir se o "não lembro" de Vítor é esquecimento ou um jeito de cumprir a promessa.
- **Como o chapéu chegou a Tomás.** Achado, emprestado ou pego de brincadeira. Isso muda o tom do comentário do adulto.
- **Possessão.** Falta decidir se a missão continua disponível quando Tomás, Vítor ou outro envolvido estiver possuído, e se o pedido muda.
- **Caranguejos: ritmo.** A praia é a faixa de areia ao lado do cais, e os caranguejos saem de buraquinhos e voltam a se esconder (decisão do usuário em 08/12/2026). Falta calibrar quantos buracos há, quanto tempo cada caranguejo fica fora e se há sinal antes de ele sair, como areia mexendo, para que pegar três seja divertido sem frustrar. O GDD ainda não descreve essa praia no mapa.
- **Pão: entrega nas casas.** Decidido pelo usuário em 08/12/2026: Joana entrega de porta em porta. A ficha dela no GDD, que dizia que ela entregava na venda, foi corrigida.
- **Pão: que informação e quantas casas.** Falta escolher a pista, quem a conta e quantas portas a rota tem (ainda sem resposta) para caber numa manhã.
- **Pão: horário.** Com a regra da meia-noite proposta no PR 2, a entrega cedo pede que o jogador já esteja em terra de manhã. Falta decidir se a missão está disponível depois de uma noite no barco, que parece o caso mais natural.
- **Confiança.** Decidido pelo usuário em 08/12/2026: a confiança é narrativa, sem barra nem pontuação. Mesmo assim, algumas informações só são contadas quando o morador confia no jogador. Na prática, basta o jogo lembrar, para cada morador, se ele já confia ou não, por exemplo depois de uma ajuda no trabalho. Falta decidir o que faz cada morador passar a confiar e quais falas dependem disso.
- **Horta: quem e qual dica.** Mauro é a sugestão. Falta escolher a dica e quantas mudas o jogador planta.
- **Pesca.** Falta aprovar a mecânica de pesca como sistema do jogador e decidir seu escopo mínimo.
- **Pendências no caderno.** A anotação é automática (decisão do usuário em 08/12/2026). Falta decidir como o caderno mostra as pendências sem virar uma lista de tarefas que tire a graça da investigação.
- **Joaquim e a família.** Falta decidir como Joaquim e Elisa ficaram (separados, ele foi embora sem explicar, ou ela sabe onde ele está) e o que Mauro e Duda pensam do sumiço. A fala "meu avô sumiu" pode ser de Duda e abrir uma pendência no caderno.
- **Divergência no GDD: possessão de Joaquim.** O GDD tem um trecho que descreve Joaquim possuído, mas o idoso nunca é possuído. O trecho precisa ser revisto ou removido.
- **Mapa: ruína e plantação (tarefa aberta).** O GDD cita a ruína e as hortas na rota dos fundos, mas nenhuma das duas tem posição definida no mapa. A ruína precisa abrigar a entrada da mina, e a plantação precisa caber na missão da horta.
- **Revisar famílias e casas (tarefa aberta).** Com o idoso na ilhota, conferir a distribuição dos 30 moradores entre as casas da ilha principal e ver se falta ou sobra casa. O GDD já apontava essa pendência.
- **Quantas missões e quem dá.** Falta uma lista de outras missõezinhas, uma por casa ou por morador.

## Próximo passo

O resumo consolidado de todas as decisões de 08/12/2026, incluindo as do PR #2, está em [docs/design/decisoes-2026-12-08.md](../../../docs/design/decisoes-2026-12-08.md).


Quando o usuário aprovar a ideia, ela entra no GDD e no plano de missões como regra. Para implementar, abre-se uma spec numerada (maior número existente + 1) com o recorte jogável da missão do chapéu e os critérios de aceite.
