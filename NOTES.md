# Notas — Freyja (21/12/2026)
## Estado
- [226 · Ilha viva](specs/226-ilha-viva/validacao.md) em 21/12. Vento e mar, atmosfera e acabamento em Coastal Sun. [Comparar os cinco horários](specs/226-ilha-viva/comparar.html).
  Play Mode confirmou 70 lampiões, pausa, abertura, virada e quatro ciclos de 24h. Preservados sol e exposição em 1.164 amostras. UnityGLTF ainda acusa metadados ausentes.
- Dez pombos em voo sobre o cais. Modelo `fa175bc0`, rig de 32 ossos, textura 2K e ciclo `Fly` em `Source/Blender/Animais/Pombo/Pombo_Voo.blend`; Auto Rig no Tripo custou 20 créditos (saldo 80). Volta completa validada em Play Mode; menor distância entre aves 1,10 m, com captura em `output/Pombos-Ilha-PlayMode.png`. Referência em `Referencias/Fauna/Pombo_Asas_Abertas.png`.
- Quatro gatos em `Ilha_Principal`, nas imediações do largo, padaria, igreja e cais. `IslandCat` carrega com a navegação da ilha e usa um FBX com quatro materiais e o ciclo `Walk` de `Source/Blender/Animais/Gato_Ruivo/Gato_Caminhada.blend`. Play Mode (58 s): os quatro alternaram 3–5 destinos e pausas, percorreram 17–19 m e ficaram na NavMesh. Capturas da câmera do jogo em `output/Gatos-Ilha-PlayMode.png` e `output/Gato-Branco-Ilha.png` (bigodinho perto da igreja).
- Gato ruivo `4033e086`: Auto Rig no Tripo Studio (20 créditos, saldo 125). `TripoAi/Gato_Ruivo_Rig.glb` e fonte em `Source/Blender/Animais/Gato_Ruivo/`. Blender confirmou 25 ossos, pesos em todos os vértices e deformação de cabeça, cauda e pata dianteira. A textura 2K original foi extraída para `Texturas/Gato_Ruivo_BaseColor.jpg` na pasta da fonte para criar variações com o mesmo mapa UV.
- Variantes do gato na pasta da fonte: `Gata_Preta_Rig.blend` (olhos verde-amarelados) e `Gato_Bigodinho_Rig.blend` (manchas marrons nas patas traseiras com pontas brancas), com texturas 2K e prévias em `output/`.
- Lagarto rosa `ea819123`: `TripoAi/Lagarto_Rosa_Walk.glb` com `Walk` e 24 ossos, fonte em `Source/Blender/Animais/Lagarto_Rosa/`. Volta pelos 11 pontos da navegação v3 validada em Play Mode acelerado com câmera real (`output/Lagarto-Rosa-PlayMode.png`).
- Referência low poly em `TripoAi/Galinha-referencia.png`. Spec 221 integrou cinco galinhas marrons e cinco brancas, texturizadas e rigadas no Tripo. Caminhada validada por 60 s junto ao galinheiro dos Seixas.
- Galo c740f5ce: fonte do rig em `Source/Blender/Galo_Rig.blend` (29.950 triângulos, textura 2K, 16 ossos). A versão animada e reduzida fica em `Source/Blender/Animais/Galo/`.
- Integração 221/222 em 17/12: virada do dia e abertura validadas em Play Mode com a fauna ativa. F3 testa as duas, e `Esc` → `Reiniciar e ver abertura` recarrega o Dia 1 e toca a sequência direto.
- Personagem encoberto: círculo nas casas (216) e nas árvores, silhueta em barrancos e muros (218).
- 16 prefabs em NovosMoradores, agendas em world_integration. André e Vítor usam o rig de Raul. Validados 78 trechos e retorno às casas. Guias do Studio em `output/pdf/`.
- [Correções de contato](PLAYTEST-CONTATOS.md) de 20/12. Escala, apoio, assentos e 49 templates ajustados. [108 comparações](output/Contatos-Corrigidos/index.html).
- Play Mode mediu 12 turnos de apoio e 29 de alcance. Avaliar dedos, caminhada em desníveis e custo da malha deformada nos três clipes corrigidos.
- [Playtest de animações](PLAYTEST-ANIMACOES.md) (Claude, 20/12): pontos de Luana, Vítor e Rosa corrigidos; mão fica no ponto em ações com entrada. Ajoelhar (ações 08, 10, 25) em entrada, laço 1,0–3,93 s e saída; `trim` liberado para a geração 98474d3e com o mesmo rig, sem novo gate.
- Inventário móvel em output/pdf/Freyja-Studio-Inventario-de-Props.pdf. Oito props preparados e 36 modelos para adaptar.
- Freyja-Tripo-Interiores-114-Recortes.pdf reúne os 20 lotes. 114 FBXs com uma malha cada, INT-153 ausente.
- Reaproveitar INT-077, 009 e 036. INT-091 parece carteira de bolso, não a escolar.
- output/Freyja-Props-Tripo-21-23.zip reúne as pranchas e a ordem de recorte. Originais em Referencias/Inventario_Imagens_Freyja/Props-Tripo/.
- Fila dos 12 props em docs/freyja-studio/props-para-acoes.md. Testar Caixa_Mudas com Walk_Carry_Loop antes de gerar.
- Lote 23 inclui peixe e lápis. As fontes GLB de TripoAi/ ficam locais. Os modelos editáveis estão em Source/Blender/NovosMoradores/.
- Todos os 30 moradores, Lara e Breno têm saudação e uma pergunta (`IslandDialogue.Cast.cs`, achados pelo nome do objeto em `Moradores`), com retrato em `Resources/IslandUI`. Amostra de 7 conferida em Play Mode em 17/12.
- 225: escola, venda, armazém, oficina, padaria e tarefas domésticas usam os interiores. Refeita a navegação nos pisos térreos e ajustados os turnos. A feira, a pesca e a horta seguem ao ar livre.
- 225: studio_desenhar publicado pelo MCP. Nilo interage no ambiente do objeto e não através das paredes. Evidências em specs/225-vida-na-ilha.
- Spec 219 (categoria de pega "alça") na branch 219-categoria-alca: T001–T006 feitas (tela Template › Categoria: Alça; 9 templates `Alca_*`), avaliada e integrada à main em 17/12. Adiar ajuste fino dos templates.
- Categoria "Item na mão" (17/12): peixe, lápis, giz, bola, pão e atadura (fonte `TripoAi/items-pegar`, recorte em `Source/Blender/ItensPegar`, props em `Art/Props/Tools/Pegar`); 18 templates. Editor agora mostra em faixa se edita a categoria ou um objeto e tem vistas Perspectiva/Frente/Cima/Direita/Esquerda. Commit e push na main em 17/12; falta o ajuste fino dos pontos de pega.
- Playtest de 17/12: aviso de embarque no galpão do píer, relógio ligado por padrão (96 s por dia, F3 pausa), `Marcadores` somem ao jogar (`EditorOnlyMarkers`) e o E prefere quem está à frente (`ConversationCost`).
## Pendente
- Specs 223 e 224 (integradas à main em 18/12): câmera fixa + auditoria pelo marcador `Entrada`; ferramenta `Freyja/Portas visíveis/` gira ou muda casas com pontos, luzes, caminho e NavMesh. Etapas 1–3 e caminhos aplicados e salvos: 22/22 portas visíveis, todas as ativas com caminho, 10/92 pontos encobertos; chão escondido 8,5% (base 7,8%). Depois (18/12): galinheiro girado com porta ao sul e caminho, platô vazio da Faria virou encosta sem muros, escada solta trilha_oeste 3 desligada, nome do lugar no alto da tela ao entrar (`BuildingReveal.PlaceName`). Escadas: terreno rebaixado 0,22 m sob os degraus e faixa escura na quina (`Degrau Quina.mat`). Banco oeste do largo movido para o sul do chafariz (396; −8,2), virado para a câmera. Poço: modelo Tripo (`TripoAi/fonte`, reduzido a 23 mil triângulos) dentro do prefab `StoneWell_CollectWater`; cilindros provisórios da Cisterna desligados. Pendente: testes manuais da 224.
- 221 (Dia de Artur): falta ligar a virada ao fim das 18h e trocar os sons provisórios. Progressão e possessão aguardam o playtest web (161). Abertura 222 aguarda avaliação de ritmo, sons e falas.
- 225: o fim do turno solicita a saída da ação Studio. Corrigida a tentativa de levantar após tarefas em pé.
- Spec 220: Amélia, Joaquim, oficina da Nina e galinheiro dos Seixas em prefabs modulares na Ilha_Principal. Play Mode validou percursos e corte de interior. Acesso à oficina pela escadaria da igreja. Aguardando avaliação.
- Avaliação da 218 e do círculo nas árvores (`TreeCover.cs`; árvore nova precisa de malha com Read/Write).
- 199: luminárias e geração em cópia (T006, T009–T012).
## Cuidados
- `BuildTerrain174.Build` apaga NPCs e rotinas colocados à mão.
- Não apagar `Island023Tripo`, os materiais de `Island023` nem `Relevo037`.
- 13 testes de Editor falham sem relação com o jogo: 10 antigos e 3 do conteúdo novo do Studio (17/12).
