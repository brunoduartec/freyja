# Spec 222 — Abertura: tempestade e chegada

**Branch** `222-abertura-tempestade` (a partir da 221) · **Data** 17/12/2026 · **Estado** aprovada e implementada, aguarda avaliação do Bruno

**Pedido do Bruno:** "uma cena para o começo do jogo mostrando os três no barco e com uma tempestade e daí pisca e eles estão chegando na ilha como se nada tivesse acontecendo".

## Fatos

- Cânone v0.7.3: a tempestade arrasta Nilo, Lara e Breno até a ilha e danifica o barco. Maura a provocou, e isso só se revela tarde.
- O "Bote dos visitantes" é aberto, com cerca de 3,6 m, bancos para três e remos. Não tem mastro. Fica atracado no píer da ilha v3.
- Os três têm modelo e esqueleto humanoide. Há animações de sentar e agachar, mas nenhuma de remar.
- A água da 210 ondula no máximo 0,2 m. Não há chuva nem raio no jogo.
- "Novo jogo" (211) leva direto ao controle no cais. A 221 (FR-007) prevê abrir o Dia 1 com o galo vermelho.

## Percurso e aceite

- **P1 · Ver a abertura.** Após "Novo jogo": tempestade → clarão → chegada calma → desembarque → galo vermelho → controle no cais às 8h. Dura de 30 a 45 s, contando o galo.
- **P1 · Pular.** Uma tecla pula tudo e entrega o mesmo estado final: hora, posição, câmera e barco.

## Requisitos

- **FR-001 Tempestade (12–18 s).** Noite em mar aberto, sem ilha à vista. Os três no bote, que sobe, desce e inclina com as ondas. Chuva, vento, ondas altas e raios. Os três se seguram, sem controle do jogador.
- **FR-002 Piscar.** Um raio próximo deixa a tela branca. No auge do branco a cena troca, sem mostrar o barco encalhando ou alguém caindo.
- **FR-003 Chegada (8–12 s).** Amanhecer claro e mar liso. O bote desliza até o píer com os três sentados, secos e tranquilos. Ninguém comenta a tempestade. Um corte curto mostra os três andando no píer, sem moradores por perto.
- **FR-004 Dano discreto.** Na chegada, o bote tem um dano que não existia na tempestade, visível sem destaque da câmera nem texto. Ele continua no bote atracado durante o jogo.
- **FR-005 Galo.** Só depois do desembarque, usar a sequência do galo possuído da 221, sem duplicá-la. A imagem "Novo dia" não aparece nesta abertura.
- **FR-006 Sem pista de Maura.** Nada na cena sugere autoria ou magia além do próprio corte.
- **FR-007 Sons.** Chuva, trovão, vento e mar calmo provisórios, gerados no projeto e trocáveis no Inspector. Sem áudio de terceiros.
- **FR-008 Isolamento.** Mar, céu, luz e clima voltam ao normal no fim ou ao pular. A abertura toca só em "Novo jogo", nunca ao recomeçar o dia, e pode ser repetida pelo F3.

## Fora do escopo

Conserto do barco, revelação de Maura, dublagem, créditos do Tripo e mudanças na água do jogo normal.

## Verificação

Play Mode na `Ilha_Principal`: abertura inteira, pulo em cada plano e repetição pelo F3, com o mesmo estado final e sem erros novos no Console. Screenshots dos três planos pela câmera real.

## Decisões (17/12/2026)

Bruno aprovou a spec com as quatro propostas. O assistente do projeto repassou depois o ajuste dele na ordem (item 3).

1. **Dano no barco.** Um remo partido e uma tábua rachada na proa. Ninguém comenta.
2. **Falas.** Cinco falas curtas, só na tempestade, na mesma coluna das conversas, com rosto e nome, (pedido do Bruno em 17/12, substitui a proposta sem falas): Breno "A previsão era de sol!"; Lara "Lá vem outra! Segurem firme!"; Nilo "Não enxergo mais a costa!"; Breno "Alguém anota: da próxima, a gente vai de ônibus!"; Lara "Nilo, o remo! Segura o remo!".
3. **Ordem com o galo.** O galo só canta depois que os três pisam no píer: tempestade → clarão → chegada → desembarque → galo → controle.
4. **Hora da chegada.** Por volta das 6h, antes do canto. Pelo GDD, a possessão exige mais de 30 pessoas em terra ao amanhecer.
5. **Falas antigas.** Breno e Artur ajustados ao cânone v0.7.3.
