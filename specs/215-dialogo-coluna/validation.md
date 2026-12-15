# Validação 215 · 15/12/2026

Unity 6000.3.25f1, `Ilha_Principal` em Play Mode, Editor próprio da worktree. Conversas abertas e falas escolhidas por script; teclas por eventos sintéticos do Input System. Mouse, rolagem e controle físico não foram testados. Cena não salva.

| Verificação | Resultado |
|---|---|
| Três moradores | Todas as perguntas respondidas. A terceira do Ivo só aparece após Nuno e Luana, como antes. [Ivo](captures/ivo-tres-perguntas.jpg) |
| Quatro rotações × três moradores | Nos 10 casos elevados: zoom 4,0 → 3,6, rotação inalterada, giro bloqueado e dupla entre 61% e 73% da largura. Nos 12, posição, rotação e zoom restaurados ao sair. |
| Teclas | 2, setas, Enter e Esc. Um Esc encerra sem abrir a pausa. |
| Mostrar pista | Reação do Nuno na coluna, com um único registro ao repetir. [Nuno no cais](captures/nuno-cais.jpg) |
| Venda | Luana posicionada só no teste, vista interna preservada. [Venda](captures/venda.jpg) |
| Legenda a 140% | Fala atual e ações visíveis em [16:9](captures/legenda-140.jpg) e [4:3](captures/legenda-140-4x3.jpg). |
| Câmera de ombro | Onde ela é usada, o close desloca a dupla para a área livre. Estado forçado no teste. [Close](captures/close-interior.jpg) |
| Console | Zero erros do jogo na rodada final. |
| Testes | Rotina do Nuno em Play Mode aprovada. No Editor, 11 de 318 falham, as mesmas 11 sem esta entrega. |

## Ajustes feitos durante a validação

- Ivo e Luana continuavam andando, saíam do alcance e encerravam a conversa. Agora qualquer morador para ao conversar e retoma a rotina ao sair. Os dois ficaram imóveis por 2,5 s após reabrir e voltaram a andar ao encerrar.
- A IMGUI sai mais clara no espaço de cor linear. A coluna compensa as cores. Caderno e inventário não mudaram. Medido na Game View; falta conferir num build.

## Limites

- **Construção na frente (RF-03).** Nas posições medidas, Ivo ficou encoberto a 135°. Nuno também ficou atrás de um telhado ao passar por trás de uma casa a 45°. Em vista ortográfica, deslocar ou aproximar não resolve. A coluna e o retrato continuam legíveis. Girar a vista antes de conversar pode ajudar.
- Outros moradores que passam podem cruzar a frente da dupla.
