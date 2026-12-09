# Spec 183 — Túnel da mina sob a ilha até a ilhota

Fonte: `plantas-freyja.pdf`, página 22 ("Mina", esquema com comprimento fora de escala). Pedido do Bruno: "um túnel para passar por debaixo da ilha até a ilhota". Liga a porta pregada da Ruína (spec 179), que passa a ser a entrada de verdade, à ilhota ao norte, onde fica o lote do Joaquim.

## O que a planta pede (x ao longo do túnel, y largura)
- Descida da ruína: escada em x 0–3,6 (y 1,8–3,6).
- Túnel 1 de 1,8 m de largura; sala do meio de 5,4 × 5,4; túnel 2 de 1,8 m; subida à ilhota: escada em x 27–30,6.
- Objetos: vagonete virado (6,5; 1,95), poça (9,4; 2,0), escoras (15,0; 0,4), placa antiga da mineração na parede da sala (14,4; 4,95) como **objeto de missão**, trilhos (19,0; 2,55), poça (21,5; 1,95).

## O problema real na ilha v3 (medido)
- O piso da ruína está a **24,3 m** de altitude, com a porta da mina no lado sul (z ≈ 40).
- A ilhota fica a ~52 m ao norte (centro z 96), com o chão a ~3 m. No meio está o estreito, com o fundo do mar a **−16 m** (z 64–80).
- Um túnel que passe por baixo do mar precisa descer uns 43 m e subir uns 25 m. Escadas de 3,6 m não cobrem isso, e o controle do jogador não sobe escada de mão. O terreno é um heightmap e não pode ter buracos.

## Proposta
1. **Túnel enterrado em escala real, sem tocar no terreno.** A mina é montada como um volume fechado (piso, paredes de pedra, teto com escoras) a cerca de −24 m, com uns 5 m de rocha sob o fundo do mar, seguindo a linha reta ruína → ilhota. Os trechos ficam esticados para cobrir os ~52 m: túnel 1 com ~22 m, sala do meio de 5,4 × 5,4, túnel 2 com ~22 m. Os objetos ficam nas posições relativas da planta.
2. **Poços nas pontas, com passagem escurecida.**
   - Na ruína, a porta pregada vira uma porta aberta com tábuas soltas, e a escada da planta (3,6 m) desce até a boca de um poço.
   - Ao entrar, a tela escurece por cerca de 1 s e o jogador aparece no pé da escada, já no túnel.
   - Do outro lado, a escada de subida leva a uma tampa de poço de pedra na ilhota, perto do lote do Joaquim, e funciona do mesmo jeito.
   - Isso exige um script novo e pequeno (`PassagemMina`): gatilho, fade e reposicionamento, que funciona nos dois sentidos. O projeto não tem nenhum hoje.
3. **Luz:** escuro de mina, com 4 a 5 lampiões a óleo nas escoras e na sala do meio, iguais de dia e de noite. A luz do sol e do céu não entra no túnel.
4. **Colisão:** paredes, teto e objetos com colisão. As escadas são só visuais, com rampa invisível, como nas entregas anteriores. As poças não bloqueiam.
5. **Ilhota:** uma tampa de poço de pedra com a escada saindo dela, num ponto plano perto da casa do Joaquim, sem mexer no lote.

## Aceite
- No Play Mode, a pé: entrar pela porta da ruína, descer, percorrer o túnel 1, a sala com a placa, o túnel 2 e subir, aparecendo na ilhota. Depois fazer o caminho inverso.
- Não atravessar paredes nem ficar preso. Console sem erros novos.
- Vista de cima do túnel conferida com a página 22. Fotos: entrada na ruína, túnel com lampião, sala com a placa, saída na ilhota.
- Medidores lidos antes e depois. Página privada. Sem merge na main e sem push antes da sua avaliação.

## Fora do escopo
- O interior da casa do Joaquim e mudanças no lote dele: hoje a ilhota já tem o lote "Joaquim" com o modelo L4 da v3.
- Interação com a placa além de marcá-la como objeto de missão.
- Vagonete andando e sons.
- Mudar o terreno, o mar ou a ruína além da porta.
