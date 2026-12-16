# Piloto de substituição da casa B2 por módulos

**Branch** `158-piloto-substituir-casa`

**Data** 05/12/2026

**Estado** Piloto validado. Casa anterior ativa por padrão.

## Objetivo

Substituir em caráter de prova uma única casa da ilha por uma montagem do
kit. A candidata é a **B2, Casa do Largo Esquerdo (Tripo 03)**. O lote tem
evidência anterior de passagem e colisão com um protótipo por painéis,
o que permite comparar a nova montagem com a casa instalada.

## Cenários e aceite

### P1 — Reconhecer e acessar a B2 no lote original

Na cena principal, o jogador se aproxima pelo caminho da vila e
reconhece a B2 pela fachada e pela entrada. Com a porta aberta, entra,
atravessa a zona interna de circulação, retorna e sai pelo mesmo acesso.
A casa modular deve ficar apoiada no terreno e a soleira deve conectar
o caminho ao piso. Com a porta fechada, a passagem fica bloqueada.
Paredes e janelas mantêm o limite físico da casa.

### P2 — Conferir os módulos e a moradia

A fachada e o interior usam peças individuais do kit. Quem revisa a
montagem consegue identificar os painéis, esquadrias, piso, cobertura e
móveis usados. O interior da prova parte do lote e das rotinas de Nuno,
Lídia e Bia. Prever zonas de estar, preparo, apoio às encomendas e dormir
com privacidade. Conferir a distribuição e a capacidade de acomodar três
moradores com os volumes reais da casa. A composição de bancada e móveis
da prova anterior serve de referência para os assets.

### P3 — Comparar e restaurar

Quem revisa compara a casa anterior e a nova no mesmo lote. Tem vistas
externas no mesmo enquadramento e uma vista interna pela câmera do jogo.
Pode restaurar a casa anterior e confirmar o acesso pelo mesmo percurso.

### Casos de atenção

- Se a planta modular ultrapassar a área disponível, ajustar a quantidade
  ou combinação de painéis. Preservar a escala do personagem e das
  esquadrias e registrar a diferença de footprint e acesso.
- Conferir o espaço varrido pela porta, a junta entre piso e soleira e as
  esquadrias abertas. A câmera deve manter a leitura da entrada e da
  circulação próxima à parede.
- Registrar lacunas do kit ou do layout. Se o interior coerente para os
  três moradores exigir uma ampliação incompatível com o lote, apresentar
  a limitação e manter a substituição como prova reversível.

## Requisitos

- **RF-001** O piloto cobre a B2 na cena principal, no lote e na orientação
  atuais, preservando as referências de moradores e os acessos existentes.
- **RF-002** A nova casa deve usar o kit modular para piso, paredes,
  esquadrias e cobertura. As peças devem poder ser identificadas e
  reaproveitadas individualmente. Registrar qualquer adaptação do kit.
- **RF-003** A proposta interna deve separar as rotinas domésticas e
  preservar uma faixa de circulação livre. Pontos narrativos e objetos
  interativos existentes devem conservar suas referências.
- **RF-004** Manter a montagem anterior disponível para restaurar a B2.
  Cada configuração deve ter uma única fachada e um único conjunto
  ativo de colisões no lote.
- **RF-005** A comparação deve registrar proporções, identidade visual,
  contato com o terreno, entrada e interior na câmera real do jogo.

## Critérios de sucesso

- **CS-001** Realizar duas travessias completas em Play Mode, uma
  caminhando e outra correndo, do caminho ao interior e de volta.
  A travessia não pode exigir salto nem contornar obstáculos invisíveis.
- **CS-002** A porta fechada e as paredes bloqueiam a passagem.
  O jogador consegue usar a entrada com a porta aberta e o piso mantém
  o apoio durante a passagem pela soleira.
- **CS-003** Entregar uma comparação antes e depois no mesmo enquadramento,
  uma captura interna com o protagonista e uma planta simples com zonas
  e rota de circulação. Identificar na planta os três leitos previstos ou
  registrar o que impede sua implantação.
- **CS-004** Restaurar a configuração anterior e repetir uma entrada e
  saída no lote. Registrar o resultado das duas configurações.

## Referências e premissas

- [Implantação residencial da spec 147](../arquivo/147-interiores-casas-ilha/implantacao.json)
  para a associação B2 e Tripo 03.
- [Evidência do piloto B2 da spec 148](../148-consolidar-kit-casas/validacao.md)
  para a passagem já observada. O resultado da nova montagem será medido
  separadamente.
- [Catálogo de interiores da spec 152](../arquivo/152-interiores-dezoito-construcoes/catalogo-interiores.md)
  e [GDD](../../GDD.md) para os moradores, as rotinas e o kit de interiores.
- Escopo restrito a uma montagem de prova. Uma decisão sobre permanência
  da nova B2 e eventual expansão para outros lotes vem após a avaliação.

**Aprovação registrada** 05/12/2026.
