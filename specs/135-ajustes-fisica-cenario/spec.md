# Especificação: ajustes de cenário e colisão

**Branch**: `135-ajustes-fisica-cenario`  
**Data**: 2026-12-02  
**Estado**: proposta para aprovação

## Cenários e testes

### 1. Objetos do largo (P1)

Ao explorar a ilha, o jogador encontra o poço em escala compatível com os personagens e bancos assentados e posicionados de forma coerente com o entorno.

**Aceite**: inspecionar o poço e cada banco presente na cena com a câmera do jogo; verificar proporção, orientação, apoio no solo e passagem livre ao redor. Ao caminhar contra suas partes sólidas por diferentes lados, o personagem não as atravessa.

### 2. Apoio no cais (P1)

Ao caminhar pelo cais, o personagem permanece visualmente apoiado sobre sua superfície, inclusive quando observado de lado.

**Aceite**: percorrer o cais, suas emendas e acessos; observar de lado e pela câmera de jogo se os pés acompanham o piso, sem flutuação ou afundamento perceptível e sem impedir a travessia.

### 3. Encontro entre personagens (P1)

Ao se aproximarem ou cruzarem, o protagonista e os moradores mantêm seus corpos separados, sem prejudicar conversas ou deslocamentos.

**Aceite**: aproximar o protagonista de moradores parados e em movimento; observar também encontros entre moradores disponíveis. Corpos não se atravessam nem permanecem sobrepostos, e os personagens conseguem continuar seus percursos e iniciar diálogos existentes.

### Casos de borda

- Encontros em passagens estreitas e aproximações simultâneas não devem prender personagens indefinidamente.
- Colisões não devem criar barreiras invisíveis distantes dos objetos ou impedir acesso a interações existentes.
- A correção do cais deve contemplar bordas, junções e transições com escadas e terreno.

## Requisitos

- **RF-001**: Ajustar o tamanho do poço para que seja reconhecível e proporcional a um personagem adulto.
- **RF-002**: Corrigir a posição, orientação e apoio dos bancos afetados, preservando caminhos e acessos.
- **RF-003**: As partes sólidas do poço e dos bancos devem impedir a passagem dos personagens sem bloquear desnecessariamente o entorno.
- **RF-004**: A superfície de apoio do cais deve acompanhar a geometria visível durante a travessia.
- **RF-005**: Personagens presentes devem evitar a sobreposição física entre si durante aproximações e deslocamentos.
- **RF-006**: Preservar a navegação, as interações e os diálogos existentes nos locais afetados.
- **RF-007**: Validar os ajustes na cena principal em execução, incluindo observação lateral e pela câmera real do jogo.

## Critérios de sucesso

- **CS-001**: O poço e todos os bancos afetados passam na inspeção visual e em aproximações pelos lados acessíveis.
- **CS-002**: Uma caminhada contínua por toda a superfície acessível do cais e suas transições não revela flutuação ou afundamento perceptível.
- **CS-003**: Em encontros frontais e laterais entre protagonista e moradores, e entre moradores disponíveis, não ocorre sobreposição persistente; ao menos uma conversa continua acessível.
- **CS-004**: Os caminhos e interações verificados antes do ajuste continuam utilizáveis após a correção.

## Premissas e limites

- Os problemas descritos são relatos do usuário; suas causas e os objetos exatos serão confirmados na investigação.
- Poço e bancos são elementos fixos do cenário; “física” significa impedir atravessamento, sem pressupor que devam ser empurráveis.
- A escala e o posicionamento serão julgados em relação aos personagens e ao entorno existentes, respeitando a direção visual do jogo.
- A entrega cobre os elementos e personagens presentes na cena principal, sem reformulação geral da navegação ou do cenário.
