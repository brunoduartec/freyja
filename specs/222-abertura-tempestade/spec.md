# Spec 222 — Abertura: tempestade e chegada

**Branch** `222-abertura-tempestade` (a partir da 221) · **Data** 17/12/2026 · **Estado** aguarda aprovação do Bruno

**Pedido do Bruno:** "uma cena para o começo do jogo mostrando os três no barco e com uma tempestade e daí pisca e eles estão chegando na ilha como se nada tivesse acontecendo".

## Fatos

- Cânone v0.7.3: a tempestade arrasta Nilo, Lara e Breno até a ilha e danifica o barco. Maura a provocou, e isso só se revela tarde.
- O "Bote dos visitantes" é aberto, com cerca de 3,6 m, bancos para três e remos. Não tem mastro. Fica atracado no píer da ilha v3.
- Os três têm modelo e esqueleto humanoide. Há animações de sentar e agachar, mas nenhuma de remar.
- A água da 210 ondula no máximo 0,2 m. Não há chuva nem raio no jogo.
- "Novo jogo" (211) leva direto ao controle no cais. A 221 (FR-007) prevê abrir o Dia 1 com o galo vermelho.

## Percurso e aceite

- **P1 · Ver a abertura.** Após "Novo jogo": tempestade → clarão → chegada calma → galo vermelho → controle no cais às 8h. Dura de 30 a 45 s, contando o galo.
- **P1 · Pular.** Uma tecla pula tudo e entrega o mesmo estado final: hora, posição, câmera e barco.

## Requisitos

- **FR-001 Tempestade (12–18 s).** Noite em mar aberto, sem ilha à vista. Os três no bote, que sobe, desce e inclina com as ondas. Chuva, vento, ondas altas e raios. Os três se seguram, sem controle do jogador.
- **FR-002 Piscar.** Um raio próximo deixa a tela branca. No auge do branco a cena troca, sem mostrar o barco encalhando ou alguém caindo.
- **FR-003 Chegada (8–12 s).** Amanhecer claro e mar liso. O bote desliza até o píer com os três sentados, secos e tranquilos. Ninguém comenta a tempestade.
- **FR-004 Dano discreto.** Na chegada, o bote tem um dano que não existia na tempestade, visível sem destaque da câmera nem texto. Ele continua no bote atracado durante o jogo.
- **FR-005 Galo.** Depois da chegada, usar a sequência do galo possuído da 221, sem duplicá-la. A imagem "Novo dia" não aparece nesta abertura.
- **FR-006 Sem pista de Maura.** Nada na cena sugere autoria ou magia além do próprio corte.
- **FR-007 Sons.** Chuva, trovão, vento e mar calmo provisórios, gerados no projeto e trocáveis no Inspector. Sem áudio de terceiros.
- **FR-008 Isolamento.** Mar, céu, luz e clima voltam ao normal no fim ou ao pular. A abertura toca só em "Novo jogo", nunca ao recomeçar o dia, e pode ser repetida pelo F3.

## Fora do escopo

Conserto do barco, revelação de Maura, dublagem, créditos do Tripo e mudanças na água do jogo normal.

## Verificação

Play Mode na `Ilha_Principal`: abertura inteira, pulo em cada plano e repetição pelo F3, com o mesmo estado final e sem erros novos no Console. Screenshots dos três planos pela câmera real.

## Hipóteses a confirmar com o Bruno

1. **Dano no barco.** "Como se nada tivesse acontecendo" vale para as pessoas. O barco guarda a marca: um remo partido e uma tábua rachada na proa.
2. **Falas.** Nenhuma na tempestade nem na chegada. Alternativa: 2 ou 3 falas curtas.
3. **Ordem com o galo.** O galo vermelho vem depois da chegada e encerra a abertura.
4. **Hora da chegada.** Ao amanhecer, por volta das 6h. Pelo GDD, a possessão exige mais de 30 pessoas em terra ao amanhecer, então os três precisam desembarcar antes do canto.
5. **Falas antigas.** Breno ("a ideia de atracar foi sua") e Artur ("Dá tempo de soltar as amarras") contradizem o novo cânone. Proposta: ajustar as duas nesta spec.
