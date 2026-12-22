# 233 · Tarefas e validação (22/12)

- [x] Etapas pelo que o jogador sabe (`FirstMission`), usadas pelo objetivo da tela e do caderno.
- [x] Falas de encaminhamento de Nuno, Luana e Ivo, e o recado a Mauro (`MauroMessage`).
- [x] Lembrete: ao mudar de etapa, em lugar novo e a cada 40 s de exploração (`FirstMissionGuide`). O texto quebra linha.
- [x] Mapa: destino circulado, nomes por visita ou citação, salão comunitário e casa dos Batista.
- [x] Lara: sinal `m01_lara_guia` e exceção de rotina até o largo, a 2,4 m/s. Para a 10 m de Nilo, retoma a 6 m e desiste após 45 s.
- [x] C04: `Trigger.EarlyAfter` dispensa a hora inicial quando a volta termina. A exceção de Caio passou a valer desde as 6h, para o caso de a cena tocar antes das 9h.
- [x] Ivo na escadaria do largo (`vida_degrau`), com pedras soltas e caixa de reparos já existentes no projeto. Fala, objetivo e mapa atualizados.
- [x] Colher de pedreiro na mão esquerda de Ivo (`studio_assentar_pedra`, ação só dele; Osvaldo segue em `studio_mureta`). Fonte Sculta e conversor em `Source/Blender/ColherPedreiro/`.
- [x] Degrau torto: a ponta direita do primeiro degrau virou `Degrau solto`, inclinado 7° e girado 6°. Não tem colisor nem altera a NavMesh. Gerar a ilha de novo pelo menu Terreno 174 desfaz a mudança.
- [ ] Play Mode dos itens de aceite da [spec](spec.md).
- [ ] Integrar à `main`, depois da validação.

## Conferido sem o Editor

- Compilação dos scripts contra as bibliotecas da Unity 2021.3, com Input System e UI simulados: nenhum erro nos arquivos alterados. O projeto usa a 6000.3, então falta compilar nele.
- Fora da Unity, com os JSON reais: 28 testes passaram, entre etapas, agendas de Lara e Caio e gatilhos. A janela da C04 foi conferida com os valores do asset.

## Conferir no Mac

1. Importar, compilar e rodar `FirstMissionTests`, `WorldEventTests` e `CinematicTriggerTests`.
2. Fazer a volta a pé, sem F3, e anotar o tempo. A meta é de 4 a 7 min.
3. Lara: caminho até o largo, espera, conversa no meio do trajeto e abandono.
4. Mapa: nomes sem sobreposição junto ao largo e entre a horta e a casa dos Batista.
5. Conversa com Ivo: a resposta ficou mais longa e precisa caber na coluna.
6. Ivo na escadaria: chega ao ponto, a colher encaixa na mão esquerda, com os dedos fechados no cabo, as pedras assentam no chão e ele não tranca a subida. A prévia foi feita no Blender, com pose aproximada.
7. Fora de ordem: Luana antes de Nuno; volta concluída antes das 9h e depois das 15h.
