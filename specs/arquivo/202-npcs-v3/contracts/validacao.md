# Contrato de validação

`specs/202-npcs-v3/evidencias/dia.json` registra versão, cena, data, velocidade do relógio, duração real, intervalo de 24 horas de jogo, 16 personagens e amostras horárias com ID, hora, posição, atividade e destino esperado. Para Bento, atividade e destino de agenda são nulos com motivo `rotina_independente`. Registrar eventos contínuos de falta de progresso durante deslocamento, saída do NavMesh, queda ou colisão, e resultado final. Valores desconhecidos devem ser explícitos.

Aceite: 24 amostras por personagem em horas sucessivas, relógio sem lacunas, nenhuma falha contínua e inspeção visual de trajetos e atividades. Detecção automática de colisão não substitui observação de atravessamentos. Guardar evidências suficientes para reproduzir a execução.

Para comparar a intenção registrada com os blocos horários dos arquivos de agenda, execute `python3 specs/202-npcs-v3/evidencias/conferir-agendas.py specs/202-npcs-v3/evidencias/dia.json` na raiz do repositório. A comparação verifica a seleção da agenda na amostra, enquanto os eventos e as posições verificam a execução.

