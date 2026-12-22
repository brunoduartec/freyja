# 230 · Tarefas e validação (22/12)

- [x] Gatilho no roteiro: `CinematicScript.Trigger` (lugar, horário, cena anterior), âncora e objetivo. 11 testes em `CinematicTriggerTests`.
- [x] `CinematicDirector` no objeto `Cais Session`. Só age com o jogador no controle. A `OpeningSequence` registra C01 e C02.
- [x] Objetos de cena no roteiro (`Prop`), soltos ou entre as mãos de um ator.
- [x] Rede no Blender: `Source/Blender/Rede230/build.py` gera a dobra (422 faces) e o monte (231) em `Art/Props/Rede230/`.
- [x] C03 em `Resources/Cinematics/M01_RedeDeCelina.asset`, com 10 s. [Contact sheet](c03-contact-sheet.png).
- [x] Pergunta “Quem é Celina?” a Rosa, registrada como depoimento, e “Próximo passo” no caderno.

## Conferido em Play Mode

- Largo antes da C02: nada toca. Com conversa aberta: espera. Ao fechar a conversa: toca. Nova entrada: não repete.
- Relógio parado durante a cena, nenhuma vara solta, Nilo sem duplicata.
- Espaço pula a cena. O caderno mostra “Rosa falou de uma Celina. Pergunte a ela.” e a linha some depois da pergunta.
- Rosa fica junto ao banco por 12 s e volta à rotina. “Reiniciar e ver abertura” zera o registro. C01 e C02 seguem tocando.
- Console sem erros novos.

## Decisões e limites

- `Interact` afastava um braço para trás e escondia a rede. Rosa usa a pose do `Fishing01_Loop`, e o código abre e junta as mãos (`CinematicActor.Fold`).
- Nos testes, o jogador foi posicionado por script no galpão e no largo. O trajeto a pé entre os dois não foi percorrido.
- Se o jogador só chegar ao largo depois das 17h, a cena fica para o dia seguinte.
