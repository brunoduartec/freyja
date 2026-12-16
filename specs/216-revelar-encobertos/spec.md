# Janela para personagens encobertos

**216-revelar-encobertos** · 15/12/2026 · Aprovada pelo Bruno em 16/12/2026

Na vista isométrica, casas na frente escondem o jogador e quem conversa com ele. A proposta abre um recorte suave na construção, só ao redor dos personagens. O resto da casa continua inteiro.

![Ivo atrás da Casa Batista, hoje e na proposta](simulacao/antes-depois.jpg)

*Simulação montada com duas capturas da `Ilha_Principal`, a 135°. O efeito ainda não foi implementado.*

## Medição atual

Em 1.486 pontos caminháveis ao ar livre, o corpo fica todo encoberto em 4,6% a 9,8% deles, conforme o ângulo. Em 21,9% isso ocorre em pelo menos uma das quatro rotações. A maior parte vem de construções. O relevo também contribui.

## Cenários de aceite

1. **Explorar (P1).** Ao passar por trás de uma casa, a janela abre ao redor do jogador, acompanha a caminhada e fecha quando ele volta a aparecer.
2. **Conversar (P1).** Se o jogador ou o morador estiver encoberto, a janela mostra os dois. A coluna, o enquadramento e o ângulo da [215](../arquivo/215-dialogo-coluna/spec.md) não mudam.
3. **Preservar o mistério (P1).** A janela mostra o que está atrás da casa, nunca o interior dela. Cômodos, móveis, pistas e moradores lá dentro continuam ocultos.

## Requisitos

- **RF-01** Abrir a janela quando uma construção encobrir a maior parte do corpo. Um poste, uma planta ou um encobrimento parcial não a acionam.
- **RF-02** Abrir e fechar em cerca de 0,3 s, com tolerância para não piscar junto às quinas ou entre casas vizinhas.
- **RF-03** Usar borda pontilhada, coerente com o visual de pixels. Sem casa semitransparente.
- **RF-04** Não deixar janelas, vidros, telhas ou móveis soltos dentro do recorte.
- **RF-05** Manter sombras, colisões, navegação, alcance de interação e regras de exame de pistas.
- **RF-06** Funcionar em todas as construções da ilha e nas quatro rotações, sem configurar casa por casa.
- **RF-07** A revelação ao entrar na venda e a câmera de ombro nos outros interiores continuam como estão.

## Critérios de sucesso

- Nos pontos medidos acima em que uma construção encobre o jogador, ele passa a ser visto nas quatro rotações.
- Dar a volta em três casas, incluindo duas vizinhas, sem piscar e sem mostrar o interior.
- Conferir conversas encobertas com Nuno e Ivo, de dia e à noite.
- Comparar o tempo de quadro com a janela aberta e fechada no mesmo ponto e registrar a diferença.
- Compilação e Console sem erros novos. Entregar capturas e um vídeo curto da caminhada.

## Fora de escopo

Personagens encobertos pelo relevo, outros moradores fora de conversa, recorte de interiores e mudanças nas casas ou na cena. Casos de relevo serão contados e registrados.

## Decisões consideradas

- **Transparência da casa inteira:** a [POC 207](../arquivo/207-interior-reveal/validation.md) observou linhas duplicadas e pior leitura.
- **Sumir com a casa:** a venda já faz isso com vizinhos, e a [213](../arquivo/213-girar-camera-venda/validation.md) registrou aparição abrupta.
- **Só o contorno do personagem:** mais simples e não altera a casa, mas esconde rosto e gestos na conversa. Fica como alternativa se a janela não agradar.

Referências em [referencias.md](referencias.md).
