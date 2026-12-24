# 239 · Paredes das casas

*24/12/2026 · Concluída: as cinco etapas estão aprovadas e na main. As dezesseis pinturas foram aprovadas em 23/12. Origem: [auditoria de texturas](../../output/Auditoria-Texturas/index.html), ponto 6. Dados por casa, técnica e cuidados: [medidas.md](medidas.md).*

As casas têm bom telhado, pedra nas quinas e janelas com madeira, mas a parede entre elas é uma cor só ([como estão](casas.jpg)). O jogador deve reconhecer cada casa pela parede: onde a chuva escorre, onde o reboco caiu, o que os moradores fazem ali. A referência é o reboco do [farol](../../output/Farol/Capturas/Farol-Dia.png).

## Etapas (cada uma termina com avaliação)

**1 · Faixas claras.** As linhas verticais claras não são frestas. São pontas das divisórias internas, que chegam até a face de fora da parede. São 65 em 12 construções, e 26 ficam em faces voltadas para a câmera. Cada ponta recua 10 cm e termina no meio da parede, que tem 20 cm. Foram ajustados também os quatro lances internos da Faria e da Moura, a prateleira da despensa da Faria, os potes sobre ela e o estoque.

**2 · Piloto: Nogueira.** Fica no largo, à vista de todo mundo, e mostra a fachada e uma lateral grande. O desenho foi aprovado em 23/12 na [prévia](../../output/Paredes239/Piloto/Antes-e-depois.png). Aplicado no jogo e validado em Play Mode: [antes e depois](../../output/Paredes239/Etapa2/index.html).

**3 · Moura e Faria (Teresa); depois Batista, Neves e Costa.**

**4 · Gomes, Marçal (Artur), Marçal (Raul), Pires e Seixas.** Aplicada, validada em Play Mode e aprovada em 23/12: [antes e depois](../../output/Paredes239/Etapa4/index.html).

**5 · Prédios públicos: Igreja, Salão, Venda, Padaria e Armazém.** Mesma técnica e mesmas regras. Os cinco tinham o mesmo creme; cada um ganhou um tom próximo. Aplicada, validada em Play Mode e aprovada em 24/12: [antes e depois](../../output/Paredes239/Etapa5/index.html).

As pinturas das dezesseis construções estão na [galeria](../../output/Paredes239/Piloto/index.html), feitas fora do Unity. Todas foram aprovadas em 23/12. As cinco etapas estão aplicadas no jogo e aprovadas.

## Como devem ser

1. **Cada casa tem a sua pintura.** Ela cobre as quatro faces inteiras, até a ponta da empena, sem repetir e sem emenda entre painéis. Hoje a mesma textura de 1 m recomeça a cada painel. É por isso que a casa do Raul parece ter papel de parede.
2. **Toda marca tem causa.** Chuva escorre do canto do peitoril. Umidade e terra sobem do chão, até 60 cm. A cor fica mais viva sob o beiral. O reboco cai perto das quinas e do pé, onde aparece a pedra.
3. **Falhas grandes têm borda.** Até três por face visível, com contorno em degraus e relevo de 1 cm, como no farol. O resto é pintura.
4. **A cor da casa não muda.** Continuam a paleta, as portas, as telhas e as chaminés da 195. A parede ganha dois ou três tons próximos da cor atual.
5. **Um sinal de quem mora ali.** Um por casa, discreto, na tabela de `medidas.md`.
6. **A parede não disputa atenção.** Porta, janela e morador continuam aparecendo primeiro. Nada pode parecer pista, número ou nome.

## Decisões aprovadas (23/12)

- **Os sinais de cada casa**, como estão na tabela de `medidas.md`.
- **A casa dos Pires entra**, porque usa as mesmas peças. Amélia e Joaquim ficam fora: são outro tipo de construção, com problema próprio.
- **Igreja, Salão, Venda, Padaria e Armazém entram**, na etapa 5, com os sinais de `medidas.md`. A Oficina da Nina e o galpão do píer ficam para depois: não usam as mesmas peças de parede.

## Fora do escopo

Paredes internas, telhados, portas e janelas. Objetos encostados nas paredes, como lenha e vasos. Posição e giro das casas.

## Aceite (Play Mode, `Ilha_Principal`, câmera real)

- **Etapa 1:** nenhuma faixa clara nas 12 construções. Por dentro, as divisórias continuam encostando na parede, sem luz passando. [Antes e depois](../../output/Paredes239/Etapa1/index.html).
- Na câmera de exploração e na de conversa, não se veem repetição, emenda a cada 1,80 m, nem linha entre os andares e a empena.
- Casas vizinhas se distinguem de longe. Moura, Costa e Marçal (Artur), hoje com o mesmo caiado, se distinguem entre si.
- Nilo atrás da casa: o recorte abre como antes, com a pintura nova. Dentro dela, as paredes baixam como antes e nenhuma falha de reboco fica no ar.
- De dia, ao entardecer e à noite, com janelas acesas. Console sem erros novos.
- Capturas antes e depois, na mesma câmera, em cada etapa. Draw calls anotados na vista do largo.

## Como executar no Mac

```sh
git fetch origin
git switch --no-track -c 239-paredes-das-casas origin/main
echo '{"feature_directory":"specs/239-paredes-das-casas"}' > .specify/feature.json
```

Se a branch já existir da etapa 1, use `git switch 239-paredes-das-casas` e `git merge origin/main`. Com a `Ilha_Principal` aberta no Editor, peça ao agente: “Leia `spec.md` e `medidas.md` da 239, prepare o plano e as tarefas das etapas 2 a 5 e implemente só a etapa 2, o piloto na Nogueira, com a pintura já aprovada em `output/Paredes239/Piloto/` (`Nogueira.png` e `Nogueira.json`; as das outras construções estão na mesma pasta). Confira se a fresta da lateral fechou. Valide em Play Mode, mostre as capturas de antes e depois e pare para eu avaliar.” Depois siga uma etapa por vez.
