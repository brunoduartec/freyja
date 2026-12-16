# Polimento visual das interfaces de Freyja

**Branch:** `168-polimento-interface`  
**Estado:** aprovada pelo usuário em 2026-12-08.  
**Base:** ilustrações em `docs/design/ilustracoes-interface/` e capturas Unity das specs 166 e 167, na mesma ordem de telas.

## Comparação e mudanças propostas

| Tela | Diferença observada | Mudança |
| --- | --- | --- |
| Exploração | Na referência, personagem, galpão e registro formam o foco. No Unity, a câmera abre mais a cena, reduz o personagem e separa o comando do elemento de interesse. | Compor uma captura representativa do percurso ao galpão, preservar controle da câmera e redesenhar relógio e prompt com marfim, marinho e margens consistentes. |
| Diálogo | A referência mostra os dois personagens em silhuetas separadas. A captura corta e sobrepõe os modelos perto da parede, com texto pequeno sem foco inicial claro. | Corrigir enquadramento e distância junto a obstáculos, e aplicar legenda maior, degradê e foco azul discreto. |
| Inspeção | A referência apresenta um objeto material no ambiente e uma folha de leitura. A captura mostra dois painéis planos sobre a câmera voltada ao píer. | Compor o aviso no cenário com uma vista de inspeção própria, papel e marcas impressas. Manter a leitura ampliada em texto renderizado. |
| Caderno | O volume, a costura e a textura das bordas dão forma ao caderno na referência. A captura parece um painel administrativo e abre com a área direita vazia. | Fundo de caderno aberto com lombada e papel discreto, abas menores, hierarquia editorial e uma pergunta ou registro inicial selecionado quando disponível. |
| Mapa | A referência desenha costa, relevo, casas e caminhos. Na captura, poucos traços flutuam sobre a página. | Produzir croqui com costa, relevo, vila e caminhos reconhecíveis usando a geografia real da ilha; manter os marcos selecionáveis em camada própria. |
| Entrega | A referência deixa interlocutor e lagarta em destaque. A captura prioriza uma caixa azul sobre uma vista geral. | Enquadrar o interlocutor quando o fluxo fornecer sua âncora e usar painel baixo, grafite e compacto, com espaço para as pistas opcionais. |
| Fim do dia | O enquadramento da referência desacelera no cais, com texto sobre degradê. No Unity, o aviso aparece na câmera da exploração, dentro de caixa azul. | Usar composição própria do cais com iluminação coerente com o horário e resultado sobre degradê, com continuação legível. |
| Menu | A referência reserva espaço no céu para a tipografia e destaca a ilha em perspectiva baixa. A captura reaproveita a câmera de jogo e coloca os controles num painel opaco. | Vista costeira dedicada, identidade tipográfica serifada e opções com foco por sublinhado. Reusar o estilo na pausa e nas configurações. |

## Direção comum

Usar marfim, grafite azulado e azul-marinho. Reservar textura a papel e encadernação, com pouca variação atrás dos textos. Aplicar uma serifada legível em títulos e uma fonte legível nos controles e legendas. Renderizar texto e controles à resolução da tela sobre o mundo pixelado. Produzir mapas e substratos gráficos sem texto incorporado, com títulos, rótulos e ações renderizados pelo jogo.

A entrega abrange assets e apresentação visual da UI, composição de câmera e iluminação de estados específicos usando a cena e o elenco existentes. Regras da campanha, persistência e remodelagem ampla da ilha requerem escopo próprio. Entrega e fim do dia continuam exercitados por chamadas de integração enquanto não houver produtor de eventos da campanha no Unity.

## Aceite

1. Capturas antes/depois das oito telas na Ilha Principal, com margens e foco coerentes. Conferir 16:9 e um formato mais estreito.
2. Em diálogo, interlocutores identificáveis na câmera, incluindo caso junto a obstáculo. Na inspeção, localizar o objeto e ler a ampliação.
3. Comparar duas pistas e selecionar os marcos no croqui. Textura, ruído e pixelização do cenário não prejudicam a leitura.
4. Navegar pelos fluxos de teclado e mouse já disponíveis, com boas indicações de seleção. Verificar compilação e Console em Play Mode.
