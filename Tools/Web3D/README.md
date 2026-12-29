# Teste 3D no navegador

Versão simples da ilha para testar os Dias 1 a 3 no celular, com os personagens do jogo. As regras e os casos vêm de `Tools/MysteryWeb`.

- Montar e abrir: `bash Tools/Web3D/scripts/montar.sh /tmp/freyja3d && python3 -m http.server -d /tmp/freyja3d`
- Testes: `node --test Tools/Web3D/tests/*.test.mjs`
- Modelos: `scripts/converter_modelos.py scripts/modelos.json <pasta>` (precisa de `pip install bpy`)
- Ameaça e cenas (29/12; a morte inicial e o possuído sorteado entraram no GDD v0.7.6 e no Unity pela spec 252, o resto segue só aqui): `src/drama.mjs` tem falas, sinais e a morte da véspera, e veste o caso sem mudar o MysteryWeb. `src/scenes.mjs` tem as cenas. O grito é sintetizado por `scripts/grito.py`; os outros sons vêm de `Assets/_Project/Audio`.
- Culpado sorteado no Dia 1 (Artur, Rosa, Nuno ou Rita): `src/suspects.mjs`. Os assuntos são os mesmos em toda partida; o conteúdo muda.
- Planta da ilha, postos e colisões: `src/layout.mjs`. Não é o terreno de `Ilha_Principal`.
- `vendor/` traz three.js 0.180.0 (MIT).
