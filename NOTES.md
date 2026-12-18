# Notas — Freyja (18/12/2026)
## Estado
- Lagarto rosa `ea819123`: `TripoAi/Lagarto_Rosa_Walk.glb` tem ciclo `Walk` e rig de 24 ossos. Fonte animada em `Source/Blender/Animais/Lagarto_Rosa/Lagarto_Rosa_Walk.blend`.
  `Ilha_Principal` usa a navegação v3 para patrulhar os 11 pontos. Volta completa validada em Play Mode acelerado e câmera real em `output/Lagarto-Rosa-PlayMode.png`.
- Referência low poly em `TripoAi/Galinha-referencia.png`. Spec 221 integrou cinco galinhas marrons e cinco brancas, texturizadas e rigadas no Tripo. Caminhada validada por 60 s junto ao galinheiro dos Seixas.
- Galo c740f5ce: fonte do rig em `Source/Blender/Galo_Rig.blend` (29.950 triângulos, textura 2K, 16 ossos). A versão animada e reduzida fica em `Source/Blender/Animais/Galo/`.
- Integração 221/222 em 17/12: virada do dia e abertura validadas em Play Mode com a fauna ativa. F3 testa as duas, e `Esc` → `Reiniciar e ver abertura` recarrega o Dia 1 e toca a sequência direto.
- `Ilha_Principal` usa só a ilha v3. A antiga saiu na 204.
- Câmera isométrica com giro, conversa em coluna (215) e interiores revelados (217).
- Personagem encoberto: círculo nas casas (216) e nas árvores, silhueta em barrancos e muros (218).
- Specs concluídas ficam em `specs/arquivo/`. Spec Kit só para features grandes.
- 16 prefabs em NovosMoradores, agendas em world_integration. André e Vítor usam o rig de Raul.
- Play Mode validou 78 trechos e o retorno dos 16 às casas. Troca de rotina aceita deslocamento já concluído.
- Guia móvel das 27 ações em output/pdf/Freyja-Studio-Guia-Mobile.pdf. Fonte em ACOES-FREYJA-STUDIO.md.
- Auditoria em output/pdf/Freyja-Studio-Animacoes-Disponiveis.pdf e no Markdown. Priorizar conversa e rega.
- Revisar apoio dos pés de Ivo em Farm_PlantSeed, Farm_Harvest e Fixing_Kneeling antes de encaixar props.
- Inventário móvel em output/pdf/Freyja-Studio-Inventario-de-Props.pdf. Oito props preparados e 36 modelos para adaptar.
- Freyja-Tripo-Interiores-114-Recortes.pdf reúne os 20 lotes. 114 FBXs com uma malha cada, INT-153 ausente.
- Reaproveitar INT-077, 009 e 036. INT-091 parece carteira de bolso, não a escolar.
- output/Freyja-Props-Tripo-21-23.zip reúne as pranchas e a ordem de recorte. Originais em Referencias/Inventario_Imagens_Freyja/Props-Tripo/.
- Fila dos 12 props em docs/freyja-studio/props-para-acoes.md. Testar Caixa_Mudas com Walk_Carry_Loop antes de gerar.
- Lote 23 inclui peixe e lápis. As fontes GLB de TripoAi/ ficam locais. Os modelos editáveis estão em Source/Blender/NovosMoradores/.
- Todos os 30 moradores, Lara e Breno têm saudação e uma pergunta (`IslandDialogue.Cast.cs`, achados pelo nome do objeto em `Moradores`), com retrato em `Resources/IslandUI`. Amostra de 7 conferida em Play Mode em 17/12.
- 225 (18/12): 29 moradores e dois visitantes usam rotinas do Studio. Bento atende no balcão. IslandWorkplaces entra na Ilha_Principal em runtime. Nilo usa registro, mural, livro, desenho, pão e mudas.
- A ação studio_desenhar foi publicada pelo Studio. Agendas e pontos em specs/225-vida-na-ilha. Há clipes substitutos e encaixes a refinar.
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
- 208, 209 e 210: avaliação em movimento.
## Cuidados
- `BuildTerrain174.Build` apaga NPCs e rotinas colocados à mão.
- Não apagar `Island023Tripo`, os materiais de `Island023` nem `Relevo037`.
- 13 testes de Editor falham sem relação com o jogo: 10 antigos e 3 do conteúdo novo do Studio (17/12).
