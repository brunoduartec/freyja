# Tarefas (174)

- [x] T1 Extrair a planta v3 para `layout.json` e as alturas atuais para `alturas-atuais-5m.json`
- [x] T2 Rascunhar `BuildTerrain174.cs` (relevo, montanha, patamares, caminhos, escadarias, volumes, matas, marcadores, relatório)
- [x] T3 Compilar no Unity do Mac e limpar o Console — compilou sem erros na 1ª vez; Console do Editor com 0 erros após gerar e salvar
- [ ] T4 Gerar só o terreno (pedido de 08/12: blocos do tamanho dos lotes só para dimensão; matas e marcadores desligados por flags) na `Ilha_Principal`; ler o relatório; ajustar traçados marcados "REFAZER" em `layout.json` — feito em 08/12. Correção no gerador: o `TerrainData` era gravado como asset antes de `SetHeights` e o heightmap ficava zerado; agora o asset é criado depois de alturas e camadas. 2 traçados refeitos (rota_fundos 1: 51° → sobe pelo oeste da horta, 29° escadaria; igreja_ruina 3: 37° → zigue-zague por (15,5; 41), 20° + 34° escadaria). Nenhum "REFAZER" restante
- [~] T5 Play Mode (parcial, 08/12, CharacterController movido por script, sem input): largo_norte sobe as duas escadarias até (373; 24) sem travar; cais_largo chega ao largo (y=7), mas o 1º trecho bate no bloco "Galpão do cais"; o bloco "Venda" encosta no vértice (391; 5) da saída do largo. Falta o restante dos percursos: percursos cais → largo → igreja → borda norte → horta → ruína → mirante e cais → praia → padaria → largo
- [~] T6 Evidências (parcial): `evidencias/vista-geral-cima.png`, `evidencias/vista-obliqua-norte.png`, `evidencias/relatorio-gerador.json`. Faltam: vista geral, cais, largo, borda norte e vídeo do percurso; parecer (adotar, ajustar, refazer)

## Rodada 2 (08/12)

- [x] R1 Caminhos desviados dos lotes sem mover lotes; relatório ganhou `folga_min_lote_m` por caminho e a lista `caminhos_encostados_em_lotes_menos_de_1m`. Só resta largo_norte ↔ Venda/Oficina com 0,6 m (o vão entre os dois tem 3,8 m; 1 m de folga exige mover um deles ~0,4 m). `largo_leste` não sai mais do largo: o Salão encosta no largo e na Faria (Amélia) (vão de 1 m) e o acesso ao Seixas passa a vir da rua da praia, entre a Padaria e o Salão.
- [x] R2 Horta em dois terraços (sul 21,5 m, norte 25,25 m) e Salão com borda seca + 23 peças `Wall_2m` no lado baixo. O desvio de ~3 m do terraço sul no relatório é a faixa de 1 m junto ao muro do terraço norte (o miolo está plano, conferido por amostragem).
- [x] R3 Pintura do terreno saía toda grama (alphamap zerado ao gravar o asset); agora asset é criado antes e alturas/pintura aplicadas depois. Pavimento e areia da praia visíveis.
- [x] R4 Vistas refeitas: `vista-geral-cima.png`, `vista-obliqua-norte.png`, `vista-largo.png`. Pendente: borda norte do largo sobe junto à Oficina (desvio 1,46 m do Largo).

## Rodada 3 (08/12)

- [x] Mirante (patamar redondo, cota fixa 25,5 m via `"altura"` no layout, para o caminho chegar a ≤ 35°) e cisterna (10,25 m) reservados, com volumes provisórios; chafariz no largo e canteiro de mudas na ilhota no layout e no gerador.
- [x] Trilhas `trilha_oeste` (passa por B e C, recuada da falésia oeste) e `trilha_leste` (8 → 7 → D, liga o mirante ao Seixas), 1,2 m, pintadas de terra. Folga ≥ 1,35 m dos lotes.
- [x] Matas com chão de grama escura (camada "Mata") e 187 árvores provisórias; marcadores da lagarta (11) e segredos (4) ligados.
- [x] Camada "Terra" (128 px, Point, gerada pelo script) pintada por inclinação (26°–36°), nas trilhas, na horta e nas mudas; areia só na praia e na linha d'água plana.
- [x] Costa norte: grade antiga suavizada (1 m, 3 passadas 7×7) na metade norte e perto do mar; queda contínua até o mar (`vista-costa-norte.png`).
- [x] Relatório sem "REFAZER"; única folga < 1 m continua largo_norte ↔ Venda/Oficina (0,6 m, exige mover lote). Vistas e `orbita-ilha-v3.mp4` (40 s, 1280×720) refeitos.

## Rodada 4 (08/12)

- [x] Oficina recuada para (-0,1; 9,5) em terraço com muro: saída norte do largo (`largo_norte`) com 1,02 m de folga; largo plano no miolo (o relatório ainda dava 0,75 m na faixa que o Salão invade; corrigido na rodada 5). Os dois caminhos desviados (cais pela praia, Seixas pela rua da praia) mantidos. Relatório: 0 caminhos a menos de 1 m de lote, 28 muros de arrimo, nenhum "REFAZER".
- [x] Costa orgânica (contorno com senoides sobre retângulo arredondado); terra só em encosta grande (26°–36°) e longe da borda dos patamares; segredos A–D levados ao ponto firme mais próximo (> 1,2 m, < 28°, fora de lote).
- [x] Provisórios: faixa da travessia na maré baixa até a ilhota (só visual, areia + pedras onde o terreno fica abaixo de 0,2 m), boca do túnel da mina na borda norte da ruína, bote dos visitantes e barco do pescador no cais.
- [x] Teste andando no Play Mode com o `CaisPlayerController` (SetMoveInput, câmera seguindo o personagem; o script reativa o controle porque a sessão do cais fica desligada): os 5 percursos chegam, 0 travadas, 0 escorregões (`evidencias/teste-andando-resultado.json`). Cais → largo: 21 s pela rua do cais, 32 s pela praia/padaria. Correção feita: as caixas "Rampa de colisão" das escadarias formavam quina na curva fechada igreja → ruína (15,5; 41) e prendiam o personagem; removidas — o piso das escadarias é o próprio terreno aplainado (degraus seguem só visuais).
- [x] `evidencias/percurso-ilha-v3.mp4` (1280×720, 2 min 37 s, os 5 percursos) e vistas na câmera do jogo com o efeito retrô 480×270: `vista-jogo-cais.png`, `vista-jogo-largo.png`. Vistas gerais refeitas.
- Limitações: terraço sul da horta continua com "desvio" ~3 m no relatório (faixa junto ao muro do terraço norte; miolo plano). Volumes e árvores seguem provisórios.


## Rodada 5 (08/12)

- [x] Horta: a borda seca de um patamar com muro não invade mais outro patamar; terraço sul plano até o pé do muro do terraço norte (desvio no relatório 3,03 m → 0,00). Largo: o Salão invade 2,5 m do retângulo do largo na planta e afundava essa faixa; lote que invade o largo agora fica na cota dele (Salão 6,25 → 7,0 m; desvio do largo 0,75 → 0,08 m). 33 muros de arrimo, nenhum caminho a menos de 1 m, nenhum "REFAZER".
- [x] Escadarias: cada degrau lê o terreno final (topo no terreno do eixo, bloco até abaixo do ponto mais baixo, no máximo 0,9 m); meio-fio inclinado `Curb_2m` do kit 020 em peças de ~2 m dos dois lados, fora das curvas fechadas e de onde outro caminho corre ao lado. Conferência por bounds: 312 peças, nenhuma flutuando; 1 meio-fio enterrado 0,26 m (largo_norte 6). Piso continua o terreno, sem colisor (`vista-escadaria-norte.png`, `vista-escadaria-igreja.png`, `vista-horta.png`).
- [x] Câmera de exploração na ilha v3: `IlhaV3Visita` (objeto "Visita à ilha v3 (teste)", desligado na cena) + `CaisSessionController.Relocate`. Ligado pelo menu Freyja/Terreno 174/Começar o jogo na ilha v3, o jogo abre com o título; ao fechar, o jogador está no cais da v3 e o `CaisCameraRig` segue em modo exploração, com recuperação de queda valendo na v3. Desligado, a ilha atual segue igual (conferido: spawn em (-34,8; -61,2), câmera sai do modo conversa ao fechar o título e segue o jogador, 0 recuperações).
- [x] Teste andando com a sessão e a câmera reais (só o input simulado): cais → largo → igreja → ruína → mirante em 47 s e cais → praia → padaria → largo em 31 s, 0 travadas, 0 escorregões, 0 recuperações; cais → largo 20 s (`teste-andando-resultado.json`). Achado no caminho: o 1º ponto de chegada caía em cima do bloco do galpão; chegada movida para o cais de pedra. Vídeo `percurso-ilha-v3.mp4` (1280×720, 81 s) e vistas `vista-jogo-cais.png`/`vista-jogo-largo.png` refeitos com a câmera do jogo.
- [x] Console: sem erros do projeto (só avisos do pacote UnityGLTF sem .meta e da conta Unity, já existentes).
- Limitações: perto da ruína `rota_fundos` e `igreja_ruina` correm lado a lado (duas escadas paralelas, a 2 m) — pede decisão de traçado. Faria (Teresa) com 0,85 m de desvio na borda (era 0,64). Volumes provisórios mantidos.


## Integração (08/12)

- [x] Escadas paralelas perto da ruína unidas: `igreja_ruina` termina em (11; 36,5) e segue pela escada de `rota_fundos` até a ruína e o mirante (uma escada só, 28°). Vértice de entroncamento herda a altura do caminho já resolvido. Trechos ≤ 33°, folga ≥ 1,02 m, nenhum "REFAZER".
- [x] Faria (Teresa) com muro de arrimo: desvio 0,85 → 0,00 m (41 peças de muro no total).
- [x] Teste andando com a sessão e a câmera do jogo: cais → largo → igreja → ruína → mirante em 45 s, cais → praia → padaria → largo em 31 s; 0 travadas, 0 escorregões, 0 recuperações; cais → largo 20 s. Vídeo e vistas da câmera do jogo refeitos.
