# Ideia — Lanterna para entrar na mina e galerias com bifurcações

> **29/12/2026:** substituída pela [spec 253](../../253-casebre-e-mina-escura/spec.md). A luz vem de uma alavanca marcada no mapa do chapéu, sem lanterna de mão. As galerias com bifurcações existem desde a 235.

**Criada:** 09/12/2026 · **Estado:** ideia do Bruno, ainda **não aprovada**. Sem número até virar spec.
**Origem:** ao aprovar o protótipo rústico do túnel 183, Bruno escreveu: "Pensei mesmo de ele só poder entrar se tiver encontrado uma lanterna, talvez dá pra fazer umas bifurcações debaixo da terra que daí o mapa tbem mostra com chegar". Em seguida pediu: "Construa reto por hora, depois pensamos nas bifurcações, mas faça já escuro".

## O que já existe (spec 183)

- Galeria reta de 52,2 m entre a porta da ruína e o alçapão da ilhota, a −24 m: rampa, corredor, câmara do meio com a placa grande da mineração, corredor, rampa.
- A mina já é escura: sem céu nem sol, névoa escura, cinco lampiões fracos com trechos escuros entre eles (`LuzDeMina`).
- Uma luz fraca acompanha o jogador lá dentro. É a futura lanterna: `LuzDeMina.jogadorTemLanterna` (hoje sempre `true`).

## Proposta para avaliar

**1. Onde o jogador acha a lanterna.** Candidata: a "lanterna desmontada" que a coordenação apontou na planta da Oficina da Nina (conferir na planta antes de decidir). O jogador recebe as peças, ou leva a lanterna a Nina para montar. Alternativa: lanterna esquecida na ruína, à vista mas fora de alcance até outra pista.

**2. A porta da mina sem lanterna.** O jogador chega à boca, olha o escuro e recua com uma fala curta ("Lá embaixo não se vê nada."). A passagem não o leva. Com a lanterna, a passagem funciona como hoje. Nada some do mapa: a boca continua visível como lugar a voltar.

**3. Bifurcações.** De duas a quatro, todas a partir do corredor atual:
- caminho principal até a ilhota (o que já existe);
- um beco sem saída com desabamento (só ambiente, e talvez uma pista);
- um ramal que sobe para outro ponto da ilha (a decidir: sob a igreja, no cais, no farol);
- uma câmara secreta pequena com um objeto da investigação, se a narrativa pedir.

**4. Como o mapa mostra as galerias.** Duas opções:
- (a) o mapa revela só o trecho que o jogador já percorreu (névoa de guerra);
- (b) o mapa completa as galerias quando o jogador lê uma planta da mina. A placa grande da câmara do meio ("MINA · GALERIA DO MAR · < RUINA  ILHOTA >") pode ser essa pista, ou uma planta em papel achada numa das galerias.

**5. Impacto nos 52 m já construídos.** A galeria reta continua como tronco. Um ramal pede uma "boca de ramal" na parede (peça nova do kit rústico), um segmento de galeria com curva e as colisões correspondentes. A câmara do meio já tem largura para receber uma saída. A regra da lanterna só troca o valor de `jogadorTemLanterna` e um teste na passagem da ruína; nada precisa ser refeito.

## Perguntas para o Bruno

- A lanterna vem da Oficina da Nina? É achada pronta ou precisa ser montada?
- Quantas bifurcações, e para onde vai o ramal que não leva à ilhota?
- Mapa por trecho percorrido (a) ou por planta encontrada (b)?
- A lanterna tem limite (óleo que acaba) ou dura para sempre?
