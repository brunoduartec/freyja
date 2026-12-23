# 238 · Escadas de pedra

*23/12/2026 · Aprovada em 23/12, nas quatro etapas. Origem: [auditoria de texturas](../../output/Auditoria-Texturas/index.html), pontos 1 a 4. Medidas, caminhos e cuidados: [medidas.md](medidas.md).*

A [escada nova do mirante](../../output/Mirante/Mirante-Escada.png) termina nos degraus lisos da antiga. Subir do largo à igreja, à ruína ou à encosta deve parecer andar pela mesma ilha: pedra gasta, junta com musgo, muretas que terminam em algum lugar. Antes disso, saem os três provisórios que ainda chamam atenção.

## Etapas (cada uma termina com avaliação)

**1 · Limpeza.**
- **Terreno:** desligar `Draw Instanced`. O chão passa a receber contorno e sombra de contato, e as linhas soltas na grama somem.
- **Torre:** remover o cubo salmão atrás da Igreja, que já tem torre própria.
- **Rede da praia:** trocar a esfera e as três estacas por um varal de 4 m, com corda, rede pendurada e boias de cortiça, mais um monte de rede no chão. Material da rede da C03. O monte da C03 sozinho tem 72 cm e sumiria na praia.

**2 · Piloto: `rota_fundos 6`.** É o lance que encosta na escada do mirante, e o terreno já acompanha a rampa. Degraus, muretas, arranques e emenda com a escada nova. Se a emenda não convencer aqui, o desenho muda antes de ser repetido.

**3 · Os outros nove lances.** O da igreja (`largo_igreja 1`) por último, porque nele Ivo trabalha e a E01 acontece.

**4 · Muros de arrimo.** Horta, Salão, Oficina e casa da Teresa. Hoje cada peça é esticada até a altura do muro, e as quinas acabam em ponta no ar. Passam a ter fiadas de pedra em tamanho real, capa e pilar em cada quina.

## Como devem ser

1. **Uma família, dois tipos.** Na vila e na subida ao mirante: degraus de 2,2 m com mureta dos dois lados. Nas trilhas leste e oeste, de 80 cm: degraus rústicos com pedra de borda baixa, sem mureta, para não estreitar a passagem.
2. **Desgaste conforme o lugar.** Perto do largo, pedra limpa e pouco musgo. Subindo a encosta, mais musgo e pedras mais irregulares. Nenhum lance é cópia de outro.
3. **Patamares.** Onde o caminho vira ou dois lances se encontram, um patamar de pedra fecha a curva. Nenhuma mureta atravessa a passagem.
4. **O pé pisa no degrau.** Cada lance ganha uma rampa de colisão a meia altura dos degraus, como no mirante. Hoje os degraus ficam em média 25 cm acima do chão em que se anda, e até 50 cm. Ninguém posiciona os pés: todos andam na rampa lisa.
5. **O traçado não muda.** Mesmos pontos, larguras e destinos. O terreno só é ajustado sob a pedra.

## Decisões aprovadas (23/12)

- **Trilhas sem mureta**, só com borda baixa, para manter a passagem de 80 cm.
- **Muros nesta spec**, como última etapa.
- **Encostas de terra na próxima spec**, porque pedem outra técnica.

## Fora do escopo

Encostas, mata e calçamento. Rebocos e interiores. `StairFootPlacement`, que continua desligado. Mudança de rota, agenda, fala ou missão.

## Aceite (Play Mode, `Ilha_Principal`, câmera real)

- **Etapa 1:** sem linhas soltas em volta do mirante, da mina e das trilhas. A silhueta de quem fica atrás de morro ou muro continua aparecendo, e a espuma do mar não muda. Draw calls anotados antes e depois, na mesma vista.
- Subir e descer os dez lances andando e correndo, de dia e à noite, sem travar, afundar nem flutuar. Topo do degrau a no máximo 10 cm da sola.
- Nenhuma grama ou terra atravessa pedra, e nenhuma pedra termina no ar.
- Os destinos alcançados antes continuam alcançados. Conferir se os moradores voltam a usar `largo_igreja 1`, `largo_norte 6` e `rota_fundos 1`, que hoje evitam.
- Ivo conserta o degrau solto como antes, com a subida livre ao lado. A E01, a C11 e a C14 tocam sem pé enterrado nem mureta na frente do rosto. A volta da M01 fecha.
- Capturas antes e depois, na mesma câmera, em cada etapa. Console sem erros novos.

## Como executar no Mac

```sh
git fetch origin
git switch --no-track -c 238-escadas-de-pedra origin/main
echo '{"feature_directory":"specs/238-escadas-de-pedra"}' > .specify/feature.json
```

Com a `Ilha_Principal` aberta no Editor, peça ao agente: “Leia `spec.md` e `medidas.md` da 238 e implemente só a etapa 1. Confira cada valor na cena antes de mudar, valide em Play Mode, mostre as capturas e pare para eu avaliar.” Avaliada a etapa 1, peça o plano e as tarefas das etapas 2 a 4 e siga uma etapa por vez, com a mesma parada.
