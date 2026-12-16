# Validação em Play Mode · 16/12/2026

Unity 6000.3.25f1, cena Ilha_Principal e câmera de gameplay. A integração do Editor foi acionada pelo CLI Unity. Posicionamento inicial por script, seguido de deslocamento através do CharacterController para as travessias. Capturas a 960 × 540, com a mesma câmera nos pares de casa aberta e fechada.

- **Cobertura.** 19 construções e 29 pavimentos. Cada piso foi ocupado separadamente. Conferimos seleção do piso, projeção dos quatro cantos no quadro, aplicação dos grupos visuais e restauração dos renderizadores ao sair.
- **Acesso.** Entrada e saída verificadas em 19 construções. Nove escadas internas foram percorridas nos dois sentidos, alcançando a cota local de 2,64 m e retornando a 0,04 m. A décima, externa, alcançou a varanda da Casa Gomes a 2,64 m e os dois cortes foram verificados no respectivo piso.
- **Revisão visual.** O primeiro enquadramento do armazém cortava um canto. A margem maior passou no teste de projeção. A revisão independente identificou um grupo de vidros solto no A2 e o quadro da Seixas sem apoio. Os vidros externos entraram no corte e o quadro ganhou uma peça de apoio visível durante a revelação.
- **Escopo.** A ruína foi testada na superfície até a boca da mina. O túnel subterrâneo usa outro percurso sob o terreno. Os blocos de cenário sem interior acessível não são alvos de corte. Nos modelos Tripo, a abertura expõe a subdivisão e os elementos já existentes, com muretas retas sobre a planta interna.
- **Limites.** A vista em 16:9 enquadra a planta. Um único ângulo ainda pode esconder faces de móveis altos ou itens atrás deles. O giro manual serve para inspecionar esses pontos. Os vizinhos são testados por volumes e podem desaparecer por inteiro. As rotas autônomas completas de NPCs e todas as interações de investigação não foram repetidas casa a casa. A validação das travessias usou controle por script, sem controle físico.

A [matriz por piso](cobertura.md) referencia os pares de capturas.

A rodada final passou nos 29 pisos. Na Casa Moura, o giro de 90° e o ajuste livre de 23° mantiveram a inclinação em 35,26°. A escolha manual de 68° permaneceu ao sair, com a casa fechada. Console final do Editor com zero erros e dois avisos.
