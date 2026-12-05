# Plano manual de validação · 154 Botão de interação contextual

Pré-requisitos: `Ilha_Principal` aberta, Play Mode, jogador no controle, Ivo com agenda ativa. Marcar cada item com data e observação.

| ID | Passo | Esperado |
| --- | --- | --- |
| M1 | Andar até o banco livre | Prompt "Sentar" com a tecla/botão em até 0,2 s |
| M2 | Afastar-se do banco | Prompt some em até 0,2 s |
| M3 | Acionar o prompt | Jogador caminha ao `approach` e senta, frente correta, sem atravessar o assento |
| M4 | Sentado, acionar "Levantar" | Jogador levanta, controle volta, prompt "Sentar" reaparece |
| M5 | Repetir M3–M4 dez vezes em cada banco | Nenhum travamento; `ReservationCount` igual ao inicial |
| M6 | Aproximar-se do banco onde o Ivo está sentado | Sem prompt nesse banco; o outro banco segue oferecendo |
| M7 | Ficar entre os dois bancos | Um único prompt, estável ao mover pouco |
| M8 | Provocar disputa de slot com o Ivo | Só um obtém; o outro sem erro no Console |
| M9 | Repetir M1–M4 com gamepad e trocar de dispositivo | Rótulo muda; ações funcionam |
| M10 | Deixar o dia do Ivo rodar nos blocos do banco | Agenda segue normal (regressão zero) |
| M11 | Console | Sem erros novos; testes `SmartObjects085` e `NpcScheduling` verdes |
| M12 | (adiado, fora desta entrega) Objeto com ação publicada diferente | Prompt com o nome da ação; executa pelo mesmo fluxo |
