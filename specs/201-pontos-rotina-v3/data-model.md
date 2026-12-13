# Modelo — spec 201

- Ponto: ID estável, região e Transform sob a rede de waypoints v3; IDs únicos e objetos ativos.
- Região: ID e conjunto de pontos usados na resolução das agendas; `home` é dependente do contexto existente.
- SmartObject: identidade, região, capacidades e slots de reserva conservados ao posicionar na v3.
- Evidência por ID: tipo de referência, origem, posição, lote, resolução e distância à NavMesh; resultados ausentes ou acima de 0,5 m são falhas.
