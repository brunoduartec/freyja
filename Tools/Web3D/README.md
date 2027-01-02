# Teste 3D no navegador

Versão simples da ilha para testar os Dias 1 a 3 no celular, com os personagens do jogo. As regras e os casos vêm de `Tools/MysteryWeb`.

- Montar e abrir: `bash Tools/Web3D/scripts/montar.sh /tmp/freyja3d && python3 -m http.server -d /tmp/freyja3d`
- Testes: `node --test Tools/Web3D/tests/*.test.mjs`
- Modelos: `scripts/converter_modelos.py scripts/modelos.json <pasta>` (precisa de `pip install bpy`)
- Ameaça e cenas (29/12; a morte inicial e o possuído sorteado entraram no GDD v0.7.6 e no Unity pela spec 252, o resto segue só aqui): `src/drama.mjs` tem falas, sinais e a morte da véspera, e veste o caso sem mudar o MysteryWeb. `src/scenes.mjs` tem as cenas. O grito é sintetizado por `scripts/grito.py`; os outros sons vêm de `Assets/_Project/Audio`.
- Culpado sorteado: quatro no Dia 1 (`src/suspects.mjs`) e três nos Dias 2 e 3 (`src/suspects-later.mjs`). Os assuntos são os mesmos em toda partida; o conteúdo muda.
- Propostas de 30/12, só aqui: desconfiar no caderno com duas pistas sem explicação (`Game.accuse`), avisos de Lara e Breno (`Game.nudge`) e suspeitos que saem sozinhos duas vezes por dia e podem ser seguidos de longe, sem gastar luz (`src/outing.mjs`).
- Caderno de quatro páginas (proposta de 31/12, só aqui): Hoje, Pessoas, Ilha e Mapa. As perguntas da ilha, as lacunas e as falas de Joaquim ficam em `src/ilha.mjs` e atravessam os três dias. O caderno anota a desconfiança sem confirmar o culpado, e a entrega aceita até duas pistas.
- Fazer com as mãos (proposta de 31/12, só aqui): `src/hands.mjs` tem os objetos que giram, a rede de Rosa e a laje da cisterna. O lagarto só vem com fruta no chão e distância. Mexer ou não na rede de Celina muda a manhã do Dia 2.
- Casa de Artur e Rosa (spec 256, etapa 1, Dia 1): `src/casa.mjs` tem os seis objetos, as falas e a regra "a mão do possuído repete"; `src/interior.mjs` tem os dois cômodos. O tempo de Artur corre enquanto Nilo anda e para com o objeto na mão. `Game.morning` e `Game.focus` limitam os lugares marcados: um de manhã, até três depois.
- Tempo (spec 259): a tela inicial escolhe entre "Por ação" (o de sempre) e "Relógio corrido" (45 s por hora, para em conversa e caderno). O fim mostra o modo e os minutos, e o registro da partida guarda `tempo` e `segundos`.
- Planta da ilha, postos e colisões: `src/layout.mjs`. Não é o terreno de `Ilha_Principal`.
- `vendor/` traz three.js 0.180.0 (MIT).
