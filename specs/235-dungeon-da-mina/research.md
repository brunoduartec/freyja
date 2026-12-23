# Decisões técnicas para testar

| Decisão | Evidência local | Verificação |
|---|---|---|
| Reutilizar as transições do túnel atual e os dois desembarques. | `PassagemMina` faz transferência de posição com fade. O alçapão liga à ilhota. | Confirmar que cada chegada fica fora do volume de retorno e em piso caminhável. |
| Dividir o ambiente subterrâneo entre galeria seca, gruta e câmara. | `LuzDeMina` hoje usa uma única bounding box, fog exponencial forte e altera sol e ambiente em late update. | Testar zonas explícitas, transição curta e restauração de luz, névoa e câmera ao sair. A névoa atual serve como base da galeria estreita. |
| Usar um lago próprio com reflexo planar adaptável. | `WaterLightReflections` calcula a referência a partir do nível do mar. `FountainWater.shader` é referência local para água em movimento no Built-in. | Comparar reflexo real e aproximação leve no mesmo enquadramento. Registrar GPU antes de aumentar resolução. |
| Tratar a emissão dos cristais como efeito local. | O GDD atribui a maldição à ira de Maura, com calendário narrativo e cura definidos. | Amarrar a intensidade ao estado narrativo aprovado e provar que o efeito independe da consulta ao mapa. |
| Prototipar a distância e cronometrar. | `CoastalDayNight` tem duração padrão de 96 s por ciclo. | Gravar hora ao entrar, ao observar a gruta, ao voltar à superfície e na chegada a um morador. A proposta de ritmo só avança após essa medição. |
