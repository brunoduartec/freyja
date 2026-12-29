# 242 · Efeitos da vila

*23/12/2026 · Aprovada em 23/12, concluída em 24/12. Origem: análise de efeitos especiais pedida em 23/12.*

A vila tem moradores trabalhando, mas de longe parece vazia: nenhuma chaminé solta fumaça e o forno da padaria não tem fogo. O jogador deve olhar para os telhados e perceber quem está em casa. Antes de ganhar efeitos, o jogo precisa ficar mais leve.

**Medido em 23/12** na tela de título (Editor, M4 Pro, 7h12): 60 ms por quadro, 53 mil draw calls e 52,7 milhões de triângulos. **Estimado** a partir da cena: as 88 luzes internas, acesas de dia, e outras três causam cerca de 16,5 mil desses desenhos. As casas, com os móveis, passam da metade do total. A câmera isométrica ainda não foi medida.

## Etapas (cada uma termina com avaliação)

**1 · Casas fechadas leves.** Móveis e luzes internas só aparecem quando o interior pode ser visto: Nilo dentro, casa aberta pela câmera, ou cena e conversa que se passam ali. Moradores, rotinas e colisões não mudam. As janelas continuam acesas à noite.

**2 · Fumaça nas chaminés.**
- **Quem cozinha:** Neves (Elisa, 6h às 14h), Faria de Teresa (Clara, 6h às 11h) e padaria (Joana, 6h às 9h). A fumaça segue a atividade real do morador. Se ele sai do posto, ela para aos poucos.
- **Outras sete casas com chaminé** (Gomes, Nogueira, Pires, Artur, Raul, Seixas e Batista): fumaça fina no café, das 6h às 7h30, e no jantar, das 19h às 21h.
- **Padaria:** ganha uma chaminé sobre o forno. O galpão não solta fumaça. Moura, Costa, Joaquim e Amélia continuam sem chaminé visível.
- **Desenho:** tufos de formas grandes, creme em cima e violeta embaixo, como as nuvens do céu. Eles inclinam com o vento da ilha, encolhem até sumir e escurecem à noite.

**3 · Fogo dentro das casas.** Forno com chama, brasas e luz tremulando. Fogão com brasa e vapor quando a chaminé da casa solta fumaça. Chama pequena nas duas velas da igreja.

## Regras

- Nenhuma luz nova: o forno e as velas usam as que já existem, e o resto brilha no próprio material.
- Fumaça, vapor e fogo sem sombra, com um material compartilhado por tipo e movimento feito na placa de vídeo.
- Chaminé e fumaça somem junto com o telhado quando a casa é cortada pela câmera.
- Cada etapa pode ser desligada para comparar no mesmo horário, como na 226.

## Aceite

- **Etapa 1:** pelo menos 40% menos draw calls no título. Medir antes e depois também no largo, no cais e no mirante, às 7h, 12h e 21h. Nas capturas, só pode mudar a luz interna que hoje atravessa as paredes.
- Entrar e sair de todas as construções com interior sem ver móvel surgindo nem luz piscando. Uma conversa em interior e a C11, que mostra a janela da escola, ficam iguais.
- **Etapas 2 e 3:** até 0,5 ms a mais na câmera do jogo, pela mediana de 300 quadros com os efeitos ligados e desligados.
- Um dia completo em Play Mode com a fumaça nos horários certos, inclusive com um morador tirado da rotina.
- Fumaça sem cobrir Nilo, rostos ou pistas. Console e testes sem falha nova.

## Fora desta spec

Poeira nos passos, vaga-lumes, folhas ao vento, faíscas do lagarto, festa e chuva. Chaminé apagada como pista da possessão depende das missões M03 a M08 e de decisão no GDD.

## A decidir

As sete casas soltam fumaça no café e no jantar? Recomendo que sim: a vila acorda e se recolhe à vista do jogador. Sem isso, só três funcionam, e nenhuma à noite.
