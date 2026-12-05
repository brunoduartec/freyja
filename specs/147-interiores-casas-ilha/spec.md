# Interiores das casas Tripo da ilha

**Branch** `147-interiores-casas-ilha`  
**Status** Aprovada em 2026-12-04  
**Data** 2026-12-04

## Entrega

Aplicar o padrão da B1 às outras 11 residências implantadas na
`Ilha_Principal`: B2–B4, A1–A4 e L1–L4. Montar as casas com um kit compartilhado derivado
dos modelos Tripo do mapa. Reaproveitar a geometria específica dos lotes
onde ela define o acesso ou a silhueta, como nas escadas de B3 e L3. Manter a B1 como referência de aceite. Igreja,
venda, oficina, salão, galpão e armazém ficam fora desta entrega residencial.

## Requisitos

1. Criar um kit de prefabs compartilhados para piso, forro, paredes internas,
   paredes lisas ou com vão, porta, janela e trechos de telhado que aceitem
   o mesmo encaixe. Padronizar dimensões de encaixe, pivôs e colisores.
   Permitir variações de material e largura dentro de cada família.
   Usar peças exclusivas para escadas, varandas, arcos, coberturas ou
   detalhes que precisem de ajuste local. Preservar a leitura da casa
   no mapa. Pequenas diferenças de fachada são aceitáveis.
2. Instalar a casa modular no lote original, com a porta principal aberta,
   o primeiro cômodo percorrível e os colisores alinhados. Preservar
   terreno, iluminação, acesso, escadas e pontos de interação. Em sobrados,
   o piloto cobre o cômodo acessível pela entrada principal.
3. Atualizar o mapa superior com o identificador e a posição das casas
   implantadas.
4. Validar em grupos geográficos para facilitar revisão: casas baixas B2–B4,
   casas altas A1–A4 e casas do leste L1–L4.

## Viabilidade de reúso

A B1 já valida a montagem por prefabs, mas a sua casca é uma peça única e
as janelas estão posicionadas no espaço da casa. Os atlas Tripo pertencem
a cada modelo. Para virar kit, é preciso extrair painéis e esquadrias com
origem local, encaixes comuns e UVs de material reutilizável.

Começar pelo piso, forro e divisões internas, que independem mais da forma
da fachada. As imagens de referência mostram esquadrias e coberturas
esteticamente próximas em B1, A1, B2 e L1. A1 e B2 são candidatas ao
primeiro teste de reúso. B3 e L3 mantêm os acessos em escada; B4 e A2
podem exigir peças específicas de varanda e arco. As semelhanças
visuais são candidaturas, com o encaixe dimensional a verificar em Blender.

## Aceite

Antes de expandir para os 11 lotes, montar A1 e B2 usando os mesmos
prefabs vinculados de piso, forro e parede interna. Registrar os
módulos compartilhados e os ajustes exclusivos de cada casa.


Para cada uma das 11 casas, comparar a fachada com a referência do mapa
e, em Play Mode com a câmera do jogo, chegar à porta a pé desde o caminho
ou escada, entrar, circular, verificar a colisão de uma parede e sair.
Registrar o resultado por lote e confirmar que a B1 continua acessível.
