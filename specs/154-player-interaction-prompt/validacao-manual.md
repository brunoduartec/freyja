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

## Evidência (2026-12-05, Play Mode na `Ilha_Principal`, acionamento por script)

| ID | Resultado |
| --- | --- |
| M1/M2 | Parcial: `CurrentPrompt` visível ("Sentar") ao teleportar para junto do banco; a tela não mostra o texto sem cursor capturado (comportamento previsto). Latência de 0,2 s não medida. |
| M3/M4 | OK por script: aproxima, senta, levanta; captura mostra pose sentada no banco. Frente da pose só vista de lado; confirmar a olho. |
| M5 | OK: 10/10 ciclos no banco oeste e 10/10 no leste (+5/5 após correções da revisão); reserva 1→0 e controle restaurado ao estado inicial em todos. |
| M6/M8 | OK: com os dois slots do leste reservados por outro dono, sem prompt e `RequestInteract` falha sem estado parcial; liberados, o prompt volta. |
| M7, M9, M10 | Pendentes: múltiplos alvos, teclado/gamepad reais, dia do Ivo rodando. |
| M11 | `SmartObjects` e `NpcUnityActivityPorts` EditMode verdes; seletor 10/10. Suíte EditMode completa: 20 de 319 falham, todas em `Freyja.StudioProof` (arquivos não tocados pela 154; causa não investigada, preexistência não confirmada em `main`). |

## Revisão (Sonnet, estática)

Corrigidos: restauração do controle agora segue a sessão (captura/modal/foco); cancela aproximação com modal aberto; animação de andar durante a aproximação; liberação só da própria reserva. Pendentes (baixos): alocação de string por frame no prompt, troca de rótulo por qualquer botão analógico, ficar sentado sob modal até ele fechar.

## Correção de posição ao sentar (2026-12-05)

Relato: o protagonista sentava ao lado do banco, deslocado para a frente do assento. Causa medida: a cápsula do `CharacterController` (raio 0,30) sobrepõe o colisor do banco na pose `use`; o `Tick` do jogador a empurrava para fora (raiz ficava junto ao `approach`). O Ivo não sofre isso porque anda por NavMesh, sem cápsula. Correção: o corpo (`CharacterController`) fica desabilitado de `Entering` até o fim de `Leaving` e é reabilitado em `Finish`; os pontos do perfil não mudaram. Evidência (Play Mode, banco oeste `sit_left`): raiz = pose (delta 0,000 nos três eixos), rotação 270°/270°, quadril a +0,09 m em X (lado do encosto) e +0,46 m acima da pose; captura mostra o personagem sobre o assento. Ao levantar: corpo reabilitado e raiz de volta ao `approach`. Pendente: conferir a altura do quadril contra a do Ivo e a pose no banco leste e no `sit_right`.
