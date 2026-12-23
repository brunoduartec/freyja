# 238 · Tarefas

- [x] T01 Base: capturas de antes (dez lances, muros, provisórios), draw calls, rotas alcançadas e uso dos lances pelos moradores. Evidência: `output/Escadas238/` (`Antes/`, `rotas-antes.json`, `capturar.sh`); 54 de 63 rotas completas; `rota_fundos 1`, `largo_norte 1` e `largo_igreja 1` contornados, `largo_norte 6` parcial.
- [x] T02 Etapa 1: `Draw Instanced` desligado, torre removida, varal da praia; geradores atualizados. Evidência: `output/Escadas238/Etapa1/`, `rotas-etapa1.json` (mesmas 54 rotas); draw calls no largo 8656 → 8982, no mirante 2203 → 2525; Nilo não fica preso onde estava a torre.
- [x] T03 Gerador das escadas com o piloto `rota_fundos 6` e a emenda com o mirante. `Source/Blender/Escadas/` (`lances.json`, `Sculta/escadas.py`, `exportar_escadas.py`, `verificar.py`); [prévia](../../output/Escadas238/Previa/rota_fundos_6_jogo.png) no Blender, sem Editor.
- [x] T04 Gerador dos outros nove lances e dos patamares, sem lance repetido. `verificar.py` nos dez: livre 2,20/0,80 m, degrau a até 9,6 cm da rampa, terreno rebaixado abaixo da pedra, base enterrada, patamares a 0,8 cm. FBX ainda fora de `Assets/`.
- [x] T05 Gerador dos muros da Horta, da Oficina e do Salão, com pilar em cada quina. `Source/Blender/Escadas/{muros.json,Sculta/muros.py,exportar_muros.py}`; GLB e [prévias](../../output/Escadas238/Previa/) conferidas no Blender sobre o terreno (faces −2,2/+0,8 cm, base ≥ 32 cm abaixo, proporção ≤ 3,3:1). FBX ainda só no scratchpad.
- [x] T06 Etapa 2 na cena: piloto, terreno, grama, navegação e Play Mode. Feito em 23/12; o acesso à Horta (`acesso_horta 0`) devolveu as rotas Horta → Largo, Praia e Cais. Piloto com sola a ±9,1 cm.
- [x] T07 Etapa 3 na cena: nove lances e o acesso à Horta, degrau solto de Ivo. 54 rotas completas, sola entre -10,0 e +10,1 cm, 2ª execução sem mudança. Seis pares Igreja/Mirante ficaram 20% a 33% mais longos. Evidência: `output/Escadas238/` (`Etapa3/`, `percurso-etapa3.tsv`, `rotas-etapa3.json`).
- [x] T08 Etapa 4 na cena: muros, com a silhueta de quem fica atrás. 10 trechos, 34 `Wall_2m` desligados, 54 rotas completas (`Etapa4/`, `percurso-muros.cs`).
  Decidido em 23/12: parapeito de 36 cm como antes; caminhos Igreja → Horta/Mirante/Oficina mais longos (o atalho subia o barranco); calçamento inclinado ao pé da Horta sul fora do escopo.
- [ ] T09 Validação independente do aceite, de dia e à noite, com E01, C11, C14 e a volta da M01.
- [ ] T10 Notas, evidências e integração à `main`.
