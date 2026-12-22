# 231 · Tarefas e validação (22/12)

- [x] Formato de cena: `Walk`, `Bow`, `Write`, `Tear` e `Drop`; objeto numa mão só; sons; rastro (`Trace`); raio que esconde quem tem rotina por perto.
- [x] Fato sem câmera: `Trigger.HappensUnseen` e `Lapsed`. 14 testes em `CinematicTriggerTests`, 3 deles novos.
- [x] Pista legível: `ReadableClue`, lida com E no painel de inspeção. Registro E11 e perguntas a Caio e a Rosa.
- [x] Folha no Blender: `Source/Blender/Folha231/build.py` (96 faces), prefab `Art/Props/Folha231/Folha_Riscada`.
- [x] C04 em `Resources/Cinematics/M02_FolhaRasgada.asset`, com 12 s. [Contact sheet](c04-contact-sheet.png).

## Conferido em Play Mode

- No cais às 11h30 sem a C02, nada toca. Depois da C02 e das 11h, a cena toca uma vez, com o relógio parado.
- Longe do cais, a folha aparece depois das 15h sem tirar o controle, e a cena não toca na volta.
- A leitura registra um só fato, também ao reler, troca o próximo passo e libera as duas perguntas. As respostas entram como depoimento.
- Espaço pula: a folha fica no chão e o caderno mostra “Artur deixou cair uma folha no cais.”
- Reiniciar zera folha, registros e cenas. C01, C02 e C03 tocam.
- Console sem erros do jogo. `clock_regressed` veio dos testes, que atrasaram o relógio.

## Decisões e limites

- Corrigido no teste: com C02 e C03 seguidas perto das 14h, o diretor não via a janela abrir e a folha nunca aparecia. O horário agora é acompanhado também entre cenas.
- Há um respiro de 5 s entre duas cenas, para a C04 não emendar na C02.
- Moradores a até 12 m somem durante a cena, porque Nuno atravessava o plano. Eles voltam no fim.
- O Caio que sai é a cópia da cena. O verdadeiro segue na rotina dele, e a ida à horta fica para a E02.
- O jogador foi posicionado por script. O trajeto a pé e o som não foram avaliados.
