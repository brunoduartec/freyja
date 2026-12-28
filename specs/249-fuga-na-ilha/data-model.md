# 249 · Estado por partida

| Dono | Estado e invariantes |
| --- | --- |
| CampaignDirector | Fase ausente → em terra → partiu. A chegada e a partida são idempotentes. O dia 3 conserva a presença, limpa a perseguição e reposiciona a dupla. Novo jogo zera tudo. |
| Contagem | Moradores vivos presentes + amigos em terra, incluindo Nilo + policiais em terra. Manter registros por momento. Antes de qualquer partida de morador, com D mortes, manhã do dia 2 = 31 − D, trio reunido = 33 − D, policiais em terra = 35 − D. Na saída descontar dois uma vez do total vigente. |
| PolicePatrol | Duas referências, rota comum, próximo ponto, modo, exposição, última posição vista e tempo de busca. Sem alvo visível, nunca atualizar a posição conhecida. |
| PoliceRefuge | Último ponto seguro alcançado, acesso e saída livre. Revalidar ao capturar. Se inválido, usar abrigo público do dia. Preservar inventário, memória, pistas, progresso, mortes e tempo decorrido. |
| Missão e conversa | Marcas de ajuda, testemunho e relato por morador. Consultar vida e permissão atuais. Falta de testemunha exige outra fonte. Nenhum policial vira morador, vítima, possuído ou contribuinte. |

**Transições.** Ronda ou interrogatório → suspeita ao ver Nilo → corrida se continuar visível. Recuo durante suspeita cancela o alerta. Perder contato durante corrida → busca no último ponto → ronda após prazo. Reavistar durante busca retoma a corrida. Alcançar Nilo com caminho livre durante corrida → captura → retorno protegido → ronda. Um pôr do sol já disparado precede captura e encerra a busca.
