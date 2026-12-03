# Iluminação noturna da ilha

**Branch**: `138-luz-noturna`
**Data**: 2026-12-02
**Estado**: aprovada em 2026-12-02

## Objetivo

Deixar a ilha mais fácil e agradável de percorrer à noite, acrescentando vários pontos de luz e suavizando a escuridão das áreas mais escuras, sem perder a sensação de noite.

## Cenários e critérios de aceite

### Percorrer a ilha à noite (P1)

Como jogador, quero enxergar os percursos e seus arredores durante a noite, para caminhar e reconhecer personagens, obstáculos e objetos de interesse.

- Ao percorrer o cais, o caminho até a praça e a área da vila à noite, há novos pontos de luz distribuídos pelos trechos que mais precisem, incluindo pelo menos cinco posições adicionais coerentes com o cenário.
- Nas áreas afastadas desses pontos, o piso e os obstáculos principais ficam perceptíveis com a câmera do jogo, mantendo-se mais escuros que as áreas iluminadas.
- Rostos e pistas existentes próximos a áreas de passagem podem ser examinados sem depender exclusivamente de texto de interface; problemas encontrados são registrados.

### Transição entre noite e dia (P1)

Como jogador, quero perceber uma transição natural entre a luz do dia e a iluminação noturna, mantendo a atmosfera costeira da ilha.

- As luzes adicionais acompanham o anoitecer e o amanhecer, sem permanecer acesas desnecessariamente durante o dia.
- A cena continua reconhecível como noturna, sem clarear excessivamente céu ou cenário, e a aparência diurna não sofre mudanças perceptíveis não intencionais.

### Casos-limite

- Se um percurso não tiver suporte visual adequado para uma luminária, escolher uma posição plausível e registrar a solução sem substituir os modelos existentes.
- Se muitas luzes próximas causarem cintilação, mudanças bruscas ou degradação perceptível, ajustar sua distribuição e registrar a limitação.
- Se uma área, rosto ou pista não puder ser avaliado pela câmera real, registrar o motivo e não marcar a verificação como aprovada.

## Requisitos

- **RF-001**: Usar a cena principal e acrescentar pelo menos cinco pontos de luz noturnos, distribuídos conforme a necessidade pelos percursos entre cais, praça e vila.
- **RF-002**: Elevar moderadamente a visibilidade das áreas noturnas mais escuras, sem eliminar a diferença entre áreas iluminadas e áreas em sombra.
- **RF-003**: Preservar o ciclo existente e a transição gradual das luzes ao anoitecer e amanhecer.
- **RF-004**: Preservar os modelos existentes, as interações, a câmera e a atmosfera noturna costeira; não incluir migração nem novas dependências.
- **RF-005**: Comparar antes e depois na câmera real em pelo menos três locais representativos e verificar personagens, pistas, obstáculos e navegação; registrar horários, imagens, limitações e comportamento ao amanhecer e durante o dia.
- **RF-006**: Verificar que a alteração não introduz degradação perceptível no percurso testado e registrar qualquer limitação de desempenho ou iluminação.

## Critérios de sucesso

- Três locais representativos têm evidência comparável de antes e depois no mesmo horário noturno e enquadramento aproximado.
- O jogador consegue reconhecer o piso e obstáculos principais nos três locais e identificar ao menos um rosto e uma pista em condições reais; resultados e eventuais problemas ficam documentados.
- Pelo menos cinco novos pontos de luz estão presentes e acompanham o ciclo de dia e noite.
- Amanhecer e dia são verificados, mantendo a identidade noturna e a aparência diurna sem alterações indesejadas.

## Premissas e limites

- O pedido de clarear “um pouco” será avaliado visualmente, preservando uma noite mais escura que o dia; a intensidade final depende da avaliação do responsável.
- A entrega limita-se à iluminação e aos apoios visuais necessários para justificá-la. Não remodela personagens ou cenário.
- O visual retrô em andamento permanece preservado; a comparação de iluminação deve registrar qual variante visual estava ativa.
