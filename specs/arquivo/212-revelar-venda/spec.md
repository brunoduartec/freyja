# Revelação da venda do largo

**Branch** `212-revelar-venda` · 15/12/2026 · Aprovada em 15/12/2026

## Cenários e testes

1. **Entrada (P1).** Caminhar pelo largo, passar diante da banca externa e entrar na venda. A fachada fica completa até a travessia. Ao entrar, a câmera elevada continua acompanhando o personagem e revela loja e estoque juntos.
2. **Exploração (P1).** Passar pelo balcão e cruzar a porta interna. O enquadramento deve mostrar o personagem, a passagem e os móveis dos dois ambientes. Testar interação, diálogo disponível e retorno à exploração.
3. **Saída (P1).** Recuar na soleira durante a transição e repetir o percurso. A fachada volta à aparência inicial. Conferir outra construção ainda sem adaptação.

## Requisitos

- **RF-01** Aplicar a preferência registrada na [POC 207](../207-interior-reveal/validation.md) à venda existente em Ilha_Principal. Reaproveitar a construção modular e permitir configurar a mesma regra para outros edifícios térreos.
- **RF-02** Ocultar telhado, empenas e peças associadas. Rebaixar suavemente as paredes que obstruem a visão para 20 cm acima do piso, incluindo a divisória quando necessário. Preservar os vãos e as paredes de fundo. Evitar janelas, acessórios ou prateleiras suspensos no ar.
- **RF-03** Manter a câmera elevada durante a exploração da venda adaptada, respeitar a câmera de diálogo e conservar o retorno à câmera de ombro nas construções ainda sem adaptação.
- **RF-04** Usar a posição do personagem controlado. Manter colisões, circulação de NPCs, navegação, interações e regras de exame de pistas. A entrada isolada de NPC não revela a venda.
- **RF-05** Preservar o bloqueio da luz solar e conferir a iluminação noturna com as luzes atuais da loja, balcão e barris.

## Critérios de sucesso

- Três ciclos completos e uma inversão na entrada, com restauração da fachada, colisões íntegras e zero trocas indevidas de câmera ou de estado na porta interna.
- Evidência em Play Mode via MCP na câmera real, com exterior, entrada, balcão, estoque e saída, incluindo comparação dia/noite. Registrar travessia de NPC quando disponível, interação e retorno à exploração. Compilação e Console sem novos erros.
- Registrar a compatibilidade das demais tipologias e as limitações observadas para a próxima avaliação.

## Premissas e escopo

A [venda](../177-venda/spec.md) tem um piso de 7,2 × 5,4 m, loja e estoque, ambos acessíveis. A POC confirmou essa escala e a preferência pela revelação integral. A [entrega 210](../../210-agua-desenhada/spec.md) introduziu a câmera de ombro sob coberturas. A exceção proposta se limita à venda adaptada na câmera elevada. Sobrados, migração em lote e ferramenta de autoria ficam para avaliação posterior.
