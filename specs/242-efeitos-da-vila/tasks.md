# 242 · Tarefas

## Etapa 1 · Casas fechadas
- [x] T01 Listas do interior oculto, conferidas nas 20 construções que têm peças na lista: até 1 pixel de diferença em três das 40 vistas.
- [x] T02 `ClosedHouses` ligado à câmera. Chave `Light Closed Houses` na câmera principal.
- [x] T03 Antes e depois em quatro lugares e três horários (tabela abaixo). [Título](../../output/Efeitos242/Etapa1/Titulo-Antes-Depois.jpg).
- [x] T04 Play Mode em lote: 22 de 22 construções abrem completas e voltam ao estado anterior; C11 igual; de fora, no máximo 0,066% dos pixels mudam em cinco horários. Das 8h às 18h30, com 17 moradores andando, nenhuma das 937 peças saiu do lugar. 18 conversas abertas dentro de seis construções, de manhã e à noite: iguais. Com a câmera em movimento (abertura e os planos das 21 cenas), a troca sem corte muda no máximo 0,39% da imagem.
- [x] T05 Editor: 391 de 391. Play Mode: 82 de 83, nenhuma falha; o outro é uma amostragem da spec 118, pulada de propósito.

## Etapa 2 · Fumaça (depois da avaliação da etapa 1)
- [x] T06 Shader e malha dos tufos, com o vento da ilha. [Vídeo](../../output/Efeitos242/Etapa2/fumaca.mp4) e [quadro](../../output/Efeitos242/Etapa2/Fumaca.jpg).
- [x] T07 Três chaminés pela atividade do morador e sete pela hora; chaminé da padaria. O armazém não solta fumaça.
- [x] T08 Play Mode em lote: um dia inteiro nos horários da spec. Elisa e Joana tiradas do posto: a fumaça para em 3 s e some em 10 s. Some e volta com o telhado nas dez casas. [Atrás da fumaça](../../output/Efeitos242/Etapa2/Nilo-atras-da-fumaca.jpg), sete casas: Nilo e quem conversa com ele mudam até 5% dos pixels, na mesma ordem do ruído da imagem; sem o raio livre, Nilo sozinho mudaria 88 a 96%. Sem teste: Batista e Nogueira (ponto dentro de outra casa) e Neves (atrás do muro). Custo na câmera do jogo: +0,01 e +0,06 ms (300 pares alternados). No título, com dez chaminés, abaixo do ruído de ±0,3 ms. Testes: Editor 417/417; Play Mode 82 de 83, um pulado de propósito.

## Etapa 3 · Fogo (depois da avaliação da etapa 2)
- [ ] T09 Forno, fogões e velas.
- [ ] T10 Custo, um dia em Play Mode, notas e entrega.

## Medição da etapa 1

Unity em lote, sem janela, M4 Pro, 1920×1080, 23/12. Mediana de 18 quadros por estado, com leitura da imagem para incluir a placa de vídeo.

| Lugar | 7h12 | 12h | 21h |
| --- | --- | --- | --- |
| Título, tempo | 94,8 → 40,5 ms | 100,8 → 39,8 ms | 111,4 → 65,4 ms |
| Título, draw calls | 51.174 → 30.357 (−41%) | 49.551 → 28.869 (−42%) | 47.504 → 33.019 (−30%) |
| Mirante, tempo | 81,7 → 37,1 ms | 82,7 → 38,0 ms | 88,5 → 59,0 ms |
| Largo, tempo | 9,3 → 8,7 ms | 9,2 → 9,0 ms | 9,2 → 8,8 ms |
| Cais, tempo | 9,3 → 8,6 ms | 11,1 → 10,3 ms | 11,1 → 10,6 ms |

**Fora do previsto, aprovado em 23/12.** Às 21h, no título, o reflexo de um lampião aparece na água ao lado do cais ([detalhe](../../output/Efeitos242/Etapa1/Reflexo-21h-Antes-Depois.jpg)). A Unity usa no máximo quatro luzes por pixel em cada objeto, e as luzes internas ocupavam a vaga dele.
