# Spec 235 · Kit modular da gruta

O MCP do Sculta 0.4.7 gerou 34 modelos visuais e 11 malhas de colisão em GLB. O [catálogo](index.html) reúne as prévias e as quatro pranchas de referência. As fontes `.pipe` do pacote reproduzem os modelos individualmente com a opção de exportar a cena completa. No repositório, elas ficam em `Source/Blender/Dungeon235/Sculta/Pipe`.

## Encaixes

| Peças | Medidas e pontos de montagem |
| --- | --- |
| Galerias reta, curva e bifurcação | Vão nominal de 2,30 m nas bocas e malha de 4,80 m entre encaixes opostos. A reta corre no eixo Y das fontes. A curva abre para −Y e +X. A bifurcação abre para −Y, −X e +X. Piso na origem vertical. |
| Câmara dos Veios | Piso interno de cerca de 7 × 6 m, com bocas em −Y e +Y. Os três tetos são peças de arte com altura de montagem ajustável. |
| Margem e varanda | Módulos de 4,80 m de comprimento. Piso na origem vertical e cerca de 2 m de faixa seca. A parede da varanda fica no lado +Y da fonte. |
| Ligações | Os três modelos vencem 5,50 m. O Poço dos Vagonetes é reto, o Poço da Bomba tem dois lances e patamar de retorno, e a rampa norte avança 16,50 m. Origem no nível inferior. |
| Ponte baixa | 7,20 m de comprimento, 2,18 m de piso no colisor e deque na origem vertical. |
| Lago | Aproximadamente 20 × 14 m. Sobrepor a origem de `Lago_Superficie` e `Lago_Leito`. A superfície tem materiais separados para raso, transição e fundo. |
| Cascata | Lâmina de 6 m de altura acima da origem. Espuma e ondulação são peças independentes. |

As coordenadas da tabela são de Sculta-Pipe, com Z para cima. O exportador converte para GLB com Y para cima. O nó raiz de cada GLB leva o nome do modelo. Os arquivos `COL_*` compartilham a origem de seus modelos visuais. Os colisores das escadas usam rampas contínuas.

## Reuso previsto na spec

- `Art/Environment/EntradaMina` tem a encosta, o arco, as tábuas e o pé de cabra.
- `Art/Environment/Tunel183` e `Tunel183Rustico` têm escoras, trilhos, vagonete, placa, lampião, escada e alçapão. As Três Escoras de cada nível são montagens com essas peças.
- O mapa legível do caderno é `specs/235-dungeon-da-mina/05-Planta-Antiga.png`. O GLB da planta usa um desenho simplificado para leitura como objeto no cenário. O texto da nota do mineiro aguarda definição do roteiro.

## Verificação

O Sculta exportou os 45 arquivos em modo estrito e renderizou a união de três módulos de galeria e um arranjo com lago, ponte e cascata. As prévias confirmam escala e encaixes no kit. Há interseções intencionais entre componentes sobrepostos, como ferragens e rochas. Os cristais usam materiais emissivos nas fendas e pontas.

Os materiais de água do GLB são estáticos. Ondulação, reflexos, pulsação narrativa, topologia de exploração, câmera e Play Mode dependem da montagem no Unity.
