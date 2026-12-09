# Especificação: construções, vegetação, mar e cais da ilha atual na ilha v3

**Branch:** `175-construcoes-ilha-v3` (criada a partir da `main` em 96c0408a, na worktree `.utmp/175-construcoes-ilha-v3`)
**Data:** 2026-12-08
**Estado:** aprovada por Bruno em 08/12/2026 ("Ok"), com as escolhas abaixo
**Pedido:** "Coloque no mapa novo as construções que têm interior que construímos." Acréscimo: árvores, flores, grama, mar, píer e barcos iguais aos da ilha atual.

## Contexto

A ilha v3 (spec 174) está na `Ilha_Principal` como "Ilha v3 — teste" (origem x = 400), com 21 lotes de bloco provisório, matas de cilindro e cone, um cubo "Mar" e píer e barcos provisórios. O gerador `BuildTerrain174.cs` lê `specs/174-terreno-ilha-v3/layout.json`.

A ilha atual já tem 13 casas com interior jogável, o armazém e o cais modulares. O inventário completo está em [inventario.md](inventario.md).

## Parte 1 — Construções com interior (P1)

### Cenário

O responsável sai do cais da v3 a pé e visita cada lote com construção pronta. Entra pela porta, anda no primeiro cômodo e sai de volta ao caminho. Na Casa Marçal, sobe ao piso superior.

**Aceitação:**

- Cada construção da tabela "Lotes com construção" do inventário está no seu lote, no lugar do bloco provisório, com a frente voltada para o caminho.
- Nenhuma construção invade caminho, escadaria ou lote vizinho. Desvio de até 0,10 m entre a soleira e o patamar.
- Entrar e sair a pé de cada uma com o controle e a câmera do jogo, sem saltos e sem ficar preso. Paredes bloqueiam.
- Os lotes sem construção pronta continuam com o bloco provisório.
- A ilha atual não muda. Os prefabs são instanciados, nunca copiados ou alterados.

### Requisitos

- **RF-001:** `layout.json` ganha, por lote, um campo opcional `construcao` com o caminho do prefab, um giro e um deslocamento local. O gerador instancia o prefab no lugar do bloco quando o campo existe. Rodar duas vezes dá o mesmo resultado.
- **RF-002:** Lotes onde a construção não couber recebem o ajuste aprovado (patamar maior, giro ou recuo) no próprio `layout.json`. A tabela do inventário registra o ajuste.
- **RF-003:** Moradores, rotinas, pontos `front_*`, waypoints e navegação das casas não são levados nesta entrega. Luzes e móveis que já são filhos dos prefabs vêm junto.

## Parte 2 — Ambiente igual ao da ilha atual (P2)

### Cenário

O responsável percorre a v3 e reconhece o mesmo ambiente da ilha atual: árvores e arbustos nas matas, flores nos quintais, grama estilizada nas áreas verdes, o mesmo mar e o mesmo cais com os dois barcos.

**Aceitação:** comparação lado a lado na câmera do jogo (ilha atual × v3) no cais, no largo e numa mata. Sem queda perceptível de desempenho ao alternar as duas ilhas.

### Requisitos

- **RF-004 Árvores e arbustos:** as 185 árvores provisórias das matas viram instâncias de `MegaKitTrees156` (Pine_1, Pine_2, TwistedTree_1, CommonTree_1), com a mesma semente, e os arbustos de `Bush_Common` (157/163) nas bordas de mata e costa.
- **RF-005 Flores:** canteiros com `CoastalFlowers.fbx` (spec 083, como "Campo florido - Quintais") nos quintais das casas e bordas do largo, gerados pelo mesmo gerador, fora dos caminhos.
- **RF-006 Grama:** um segundo `CoastalGrass` para a v3, com os seus próprios assets de layout, máscara e densidade, gerados por `CoastalGrassAuthoring` a partir do terreno v3. O `GlobalWindController` existente continua sendo o único vento. Grama recortada sob as construções (como `Sem grama - Coastal Grass` no armazém e na Casa Marçal).
- **RF-007 Mar:** o cubo "Mar" da v3 dá lugar a um plano com o shader `Freyja/Island Water 079`, num material próprio da v3 com o mapa de distância da costa (`_Coast`) gerado a partir do terreno v3.
- **RF-008 Cais e barcos:** o píer e o galpão de `Cais_Modular_171` e os barcos "Bote dos visitantes" e "Barco do pescador" (`MooredBoat`) substituem `Pier_10m`, o cais de pedra provisório e os dois barcos provisórios. Os barcos da v3 apontam para o mar da v3. Os da ilha atual e a chegada de barco continuam como estão.

### Limites conhecidos

- O mar atual é um plano de 600 × 600 m centrado na origem (x de −300 a 300). A v3 (x de 325 a 475) fica fora dele, e o `_Coast` do material atual descreve só a costa da ilha atual. Por isso, um material próprio da v3.
- A grama atual é pré-calculada em posições de mundo da ilha atual. O autor de grama exige camadas de terreno `Grass` e `BeachSand`, e a v3 tem `Sand`. É preciso renomear a camada ou parametrizar o autor.
- `MooredBoat.sea` aponta para o "Mar" da ilha atual. A espuma de costa (`TerrainShoreFoamOverlay`) é ligada ao terreno atual e precisa de uma instância para a v3.

## Critérios de sucesso

- **CS-001:** Todas as construções da tabela "Lotes com construção" visitadas a pé, entrando e saindo, sem falha.
- **CS-002:** Nenhuma construção a menos de 0,5 m de um caminho.
- **CS-003:** Matas, flores, grama, mar, píer e barcos da v3 usam os mesmos assets e sistemas da ilha atual, sem cópia de FBX ou material, exceto o material do mar da v3 e os assets de grama da v3.
- **CS-004:** Ilha atual sem nenhuma mudança. Alternar "Ilha v3 — teste" continua funcionando.

## Fora do escopo

Interiores ainda só no Blender (venda, oficina, salão, padaria, igreja e demais da spec 152), moradores e rotinas na v3, troca da ilha atual pela v3, mina e travessia jogáveis.

## Escolhas aprovadas (08/12/2026)

1. Marçal (Artur): Casa Marçal 173, de dois pavimentos, com o patamar ampliado até caber.
2. Pires: B2 modular mobiliada da 158 (`B2_Modular_158`).
3. Lotes estreitos (Raul, Gomes, Amélia, Nogueira, Teresa e galpão): patamar ampliado no `layout.json` até caber, com folga para o caminho; o lote só se move se o vizinho não deixar.
4. Joaquim recebe a L4 na ilhota. Moura (Cecília) continua como bloco. O GDD v0.7 põe Cecília na B3, com Teresa e Clara; a planta v3 lhe dá lote próprio, e a divergência fica registrada.
5. Cais: `Cais_Modular_171`, com o galpão de 3,6 m, e o Armazém 172 no lote "Galpão do cais", como na ilha atual.

## Parecer (09/12/2026)

**Adotar, com uma pendência (Gomes/L3).**

- Construções: 13 instaladas, 13 cabem. 12 de 13 passaram entrar → ficar sob o teto → sair a pé, com o controle e a câmera do jogo. Teresa (B3) precisou do patamar na altura da rua (9,75) para a frente não ficar 1,8 m abaixo do caminho.
- Gomes (L3): a casa rebaixada fica com a varanda acessível só pela ponta leste, e um pilar da varanda deixa uma faixa de ~0,6 m, estreita demais para o personagem (raio de 0,30 m). Opções: (a) não rebaixar a L3 e dar a ela uma escada como a da 059; (b) usar outra casa no lote; (c) colisor próprio da varanda. Fica como bloco jogável ainda não aceito.
- B3: além da porta da frente, a casa tem uma passagem lateral aberta no colisor original (a lateral não bloqueou no teste); é do prefab da 147, não desta entrega.
- Ambiente: árvores e arbustos MegaKit, flores, grama própria, mesmo mar, píer 171 e os dois barcos. O mar da v3 não tem as cristas de espuma da costa (o shader lê a costa numa coordenada fixa da ilha atual) e a borda do terreno ainda aparece de longe sob a água, bem mais fraca.
- Ilha atual sem nenhuma mudança; Console sem erros do projeto (só os avisos antigos do pacote `org.khronos.unitygltf`).
- Divergência registrada: o GDD v0.7 põe Cecília na B3; a planta v3 lhe dá lote próprio (continua bloco).

## Parecer da rodada 2 (09/12/2026)

**Adotar.** Gomes com a escada da ilha atual: 13/13 casas entram e saem a pé. Grama e chão verde iguais aos da ilha atual em toda a área verde (59,8 mil tufos; +0,3 a 1,4 ms de render no Editor nos pontos medidos), areia igual, 805 flores em manchas. Ilha atual sem mudança. Pendência registrada: a L3 da ilha atual tem a mesma passagem estreita na varanda (corrigida só na v3).
