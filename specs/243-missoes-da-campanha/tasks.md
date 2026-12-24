# 243 · Tarefas e validação

Uma missão por entrega. A primeira é a dos [caranguejos](caranguejos.md). As demais seguem em proposta, revistas em 24/12 para ter item, dungeon ou desafio.

## Caranguejos (23/12)

- [x] Fauna da costa: nove caranguejos na areia seca a leste do cais, com ciclo próprio e fases alternadas (`CrabCycle`, `ShoreCrab`, `CrabColony`).
- [x] Rotina: a exceção `world_caranguejos_tomas` leva Tomás à praia das 6h às 19h. Lá, `CrabChaser` corre de um caranguejo a outro, com o chapéu na cabeça.
- [x] Desafio: regras em `CrabChallenge`, valores em `Resources/CrabHunt.asset`, contador e cronômetro em `CrabCounter`, música própria.
- [x] Troca: chapéu no inventário uma vez, botão "Examinar", planta no caderno uma vez e "Mina" no mapa depois disso.
- [x] Testes de Editor: 420 de 420, todos os do projeto, com os novos de `CrabHuntTests`.
- [x] Play Mode do aceite, com roteiro automático: 46 de 46 verificações. Cobre ciclo da fauna, rotina, pausa, tempo esgotado com 4/5, nova tentativa, quinta captura, troca, planta única e dia seguinte. O roteiro posicionou Nilo ao lado dos caranguejos.
- [x] Câmera real: [capturas](caranguejos.jpg). Os montinhos sumiam na areia e foram escurecidos.
- [x] Console: nenhum erro da missão. Restam mensagens do pacote UnityGLTF e da busca do Editor.
- [ ] Jogar com teclado e com controle, do aceite à entrega, e ajustar os 40 s.
- [ ] Ouvir a música da corrida e os sons de captura.

**Refazer** · Fontes em `Source/Blender/Chapeu243/` e `Source/Audio/caranguejos.py`. Depois, menu `Freyja/Caranguejos/Montar`.
