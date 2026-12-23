# 236 · Tarefas e validação (22/12)

- [x] Posse: `LizardKeeper` (pegar na horta das 6h às 18h, ombro, volta às 18h) e `ShoulderPerch`. O animal é sempre o mesmo objeto, então nunca há dois.
- [x] Cena por ação: `CinematicDirector.Perform`. Ator opcional (`Optional`): sem Caio por perto, a cena toca sem ele e sem as falas.
- [x] Gestos novos no executor: `Offer` (mão estendida), `Climb` (sobe pelo braço) e `Rustle` (folhas tremem).
- [x] Cena em `Resources/Cinematics/M02_LagartoRosa.asset`. Couve no canteiro (`Source/Blender/Couve236/build.py`, 918 triângulos).
- [x] Caderno, próximo passo e pergunta nova a Caio.

## Ajustes de animação e posição (pedido do usuário)

- Nilo e Caio ajoelhavam ~35 cm acima do chão na cena. O executor agora desce o corpo até o joelho ou o pé encostar.
- Caio estava dentro da caixa de mudas; foi para o lado dela.
- O lagarto se ergue nas patas de trás para alcançar a mão e sobe por fora do braço, sem cruzar o rosto.
- Nilo se levanta enquanto ele sobe. Trocas de gesto se misturam, em vez de saltar.
- Quem se aproxima durante a cena também some do plano (vale para C03 e C04).

[Quadros da cena](c05-quadros.png).

## Conferido em Play Mode

- Vista, pulada e sozinho no dia 2: mesmo estado final, registros uma vez cada. Sozinho, sem as falas de Caio.
- No ombro: andando, sentado, em conversa, dentro da casa dos Neves e na C03, onde aparece com Nilo.
- Às 18h volta à horta e às 19h passeia. No dia seguinte sobe de novo, sem repetir a cena. Reiniciar zera tudo.
- Caio, rastro e lagarto podem ser alcançados, com uma ação por vez na tela.
- C01 a C04 tocam. A E02 foi rodada inteira, do cais à horta. 57 testes passaram, 15 deles novos. Nenhum erro novo no Console.

## Limites

- Nilo foi posicionado por script; o percurso a pé não foi testado.
- O lagarto tem 82 cm e encolhe para 62% durante a subida, para caber no ombro.
- Às 18h ele some do ombro na hora, com um aviso na tela, sem animação de descida.
- No ombro ele fica parado, sem animação de espera.
- Sem Caio, o último plano mostra só Nilo, de costas.
