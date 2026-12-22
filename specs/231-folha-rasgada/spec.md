# 231 · C04 “A folha rasgada”

*22/12/2026 · Aprovada e implementada ([validação](tasks.md)). Continua o [plano de cinematics](../../PLANO-CINEMATICS.md) sobre os gatilhos da [230](../230-gatilhos-c03/spec.md).*

Artur arranca uma folha do caderno do cais e trata o próprio filho como visitante. A folha fica no chão e abre a M02: os nomes riscados são de gente que continua na ilha. A cena mostra o desvio, e nenhum texto diz que Artur está possuído.

## O que entra

1. **A cena**, de 10 a 12 s, no cais junto ao galpão, com Artur, Caio e Nilo:
   - Artur risca o caderno. Caio se aproxima.
   - Artur arranca a folha, que cai no chão.
   - Sem olhar para o filho, diz: “Volta pro barco.” Caio: “Pai, eu moro aqui.” Artur não responde.
   - Caio sai andando, de cabeça baixa. O último plano enquadra a folha, e o controle volta com ela visível.
2. **Quando toca:** depois da C02, das 11h às 15h, com o jogador no cais.
3. **Se o jogador estiver longe:** às 15h o fato acontece sem câmera, e a folha aparece no mesmo lugar. Se a C02 só tocar depois das 15h, tudo fica para o dia seguinte.
4. **A folha como pista (E):** abre uma leitura como a do aviso e entra no caderno como fato observado. Texto: “Em terra hoje”, com ~~Caio Marçal~~, ~~Clara Faria~~ e ~~Raul Marçal~~ riscados entre outros nomes. Ela continua no chão e pode ser relida.
5. **Duas perguntas novas**, liberadas pela leitura e registradas como depoimento:
   - **Caio, “Seu nome está riscado nesta folha.”** “Foi meu pai. Me mandou voltar pro barco. Nem me chamou pelo nome.”
   - **Rosa, “Artur riscou nomes no caderno?”** “Ele sempre confere o caderno antes do café. Hoje não conferiu. Só riscou nomes. Gente que está aqui.”
6. **Próximo passo no caderno:** ao pular a cena, “Artur deixou cair uma folha no cais.” Depois da leitura, “Os nomes riscados são de gente que continua na ilha. Pergunte a Caio ou a Rosa.”

## O que falta criar

- **No formato de cena:** ator que anda até um ponto, objeto que se solta da mão e cai, som num instante da cena e o fato sem câmera no fim da janela.
- **Gesto de rasgar:** feito por código sobre os braços, como a dobra da rede da C03.
- **Folha:** modelo simples no Blender, sem Tripo. O caderno usa o modelo que já existe no cais. O som usa `Pagina_Folha.wav`.

## Decisões a aprovar

- **Caio entre os riscados.** O GDD só diz que Artur riscou nomes de quem está em terra. O nome do filho vem do estudo “Os nomes riscados”, ainda em proposta. Recomendo incluir, porque liga a folha à cena.
- **Janela até as 15h.** O plano fala em 11h. Uma hora dura 4 s no jogo, então a janela dá 16 s para estar no cais. Artur sai do registro às 14h na rotina atual, mas a cena o posiciona de qualquer forma.

## Fora do escopo

Caio na horta (E02), a lagarta e a entrega (C05 e C06), a mudança das outras falas de Artur e vozes.

## Aceite (Play Mode, `Ilha_Principal`)

- A cena não toca antes da C02 nem das 11h. No cais, dentro da janela, toca uma vez.
- Longe do cais, a folha aparece às 15h, sem tirar o controle, e a cena não toca depois.
- Nos dois casos, só há uma folha. Ler libera as duas perguntas e atualiza o caderno, e reler não duplica a pista.
- Pular deixa a folha no chão e o próximo passo no caderno. Reiniciar zera tudo.
- C01, C02 e C03 continuam tocando. Testes cobrem a janela e o fato sem câmera, e o Console fica sem erros novos.
- Quadros da cena ficam em `specs/231-folha-rasgada/`.
