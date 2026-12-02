# Prova visual: Memória em fita

**Branch**: `136-visual-retro`  
**Criada**: 2026-12-02  
**Estado**: proposta, aguardando aprovação  
**Referência conceitual**: [Memória em fita](referencia-memoria-em-fita.png). A imagem ilustra uma intenção visual, não os modelos reais nem uma reprodução obrigatória da arquitetura.

## Cenários de uso e testes

### 1. Comparar a ilha (P1)

Como responsável pela direção do jogo, quero comparar a aparência atual com duas versões retrô do mesmo trecho da ilha para escolher uma direção visual informada.

**Aceite**: no mesmo enquadramento com personagem, construções e mar, apresentar o estado atual, uma versão com pixelização sutil e outra sem pixelização global. As duas versões devem compartilhar a mesma intenção de cor e atmosfera, para permitir comparar o efeito dos pixels.

### 2. Avaliar em jogo (P1)

Como jogador, quero caminhar e conversar em um ambiente bonito e legível, para que o estilo não atrapalhe a investigação.

**Aceite**: comparar as duas versões usando a câmera real durante caminhada e diálogo; verificar a identificação de um rosto e de uma pista pequena existente. Registrar quaisquer perdas de legibilidade ou cintilação perceptível nas bordas em movimento.

### Casos-limite

- Se a pista ou o diálogo disponível não estiver no trecho escolhido, complementar a comparação no local existente mais próximo; registrar o enquadramento utilizado.
- Se as condições reais do projeto impedirem uma comparação justa ou a execução de algum teste, registrar a limitação e não apresentá-la como aprovada.
- Se uma versão reduzir a legibilidade ou apresentar cintilação perceptível, documentar o problema e mantê-la identificada como inadequada até correção ou decisão do responsável.

## Requisitos

- **RF-001**: A prova deve usar a cena principal e os modelos de cenário e personagens já existentes, sem substituir ou remodelar suas malhas.
- **RF-002**: As variantes devem explorar a atmosfera de memória ensolarada da referência: cores suavemente envelhecidas, luz quente, sombras frias e acabamento de filme discreto, preservando o caráter costeiro da ilha.
- **RF-003**: A prova deve incluir as duas variantes descritas e uma comparação com a aparência anterior, preservando uma forma reversível de voltar ao estado anterior.
- **RF-004**: As duas variantes devem ser avaliáveis na câmera de jogo, inclusive em movimento e diálogo, com a interface legível.
- **RF-005**: A comparação deve registrar imagens equivalentes e evidência em movimento para cada versão, com indicação do trecho, condições de captura e limitações.
- **RF-006**: O resultado deve apontar os ajustes percebidos, riscos e diferenças entre a referência conceitual e os recursos existentes, deixando a escolha final ao responsável.
- **RF-007**: A prova é limitada a um trecho representativo; não estabelece a aparência definitiva de toda a ilha nem exige novos modelos, mudanças de mecânica ou migração do projeto.

## Critérios de sucesso

- **SC-001**: Três estados identificados — original e duas variantes — são comparáveis no mesmo trecho e enquadramento.
- **SC-002**: Cada variante é demonstrada em caminhada e diálogo, com rosto, pista e interface examinados; os resultados e eventuais problemas são registrados.
- **SC-003**: O responsável consegue identificar as diferenças entre as variantes e escolher uma direção ou solicitar revisão com base nas evidências apresentadas.
- **SC-004**: Os modelos existentes e a possibilidade de retorno ao visual anterior são preservados.

## Premissas e decisões pendentes

- A ilustração aprovada orienta o clima, não garante equivalência visual nem autoriza trocar os modelos.
- A constituição atual prevê pixels visíveis nas silhuetas. A versão sem pixelização global é uma **exceção experimental para comparação**, não uma mudança aprovada da direção definitiva; qualquer alteração permanente dessa regra exige decisão posterior e atualização dos documentos pertinentes.
- A aprovação desta spec autoriza planejar e executar somente a prova descrita; dependências novas ou alteração permanente de escopo devem ser apresentadas para decisão quando necessárias.
