# Especificação: troca dos modelos dos bancos

**Branch**: `137-troca-bancos`
**Data**: 2026-12-02
**Estado**: aprovada em 02/12/2026

## Cenário e teste

### Bancos da ilha (P1)

Ao explorar a ilha, o jogador vê os bancos existentes com o novo modelo fornecido, integrados ao cenário e preservando suas funções atuais.

**Teste independente**: visitar os bancos na cena principal e verificar aparência, posicionamento e funcionamento no jogo.

1. Dado um banco existente, quando visto pela câmera do jogo, ele apresenta o modelo fornecido em escala e orientação adequadas.
2. Dado um banco utilizado por personagens ou pelo jogador, suas funções existentes continuam funcionando após a troca.

### Casos de atenção

- Ajustar diferenças de dimensões e origem para evitar bancos flutuando, atravessando o chão ou obstruindo percursos.
- Registrar qualquer função existente que não possa ser preservada com o novo modelo.

## Requisitos

- **RF-001**: Substituir a aparência dos bancos existentes da cena principal pelo modelo fornecido em `TripoAi/banco`.
- **RF-002**: Preservar a localização e orientação geral de cada banco, ajustando escala e encaixe conforme necessário.
- **RF-003**: Preservar interações, pontos de uso e colisões necessários aos comportamentos existentes.
- **RF-004**: Verificar o resultado visual pela câmera do jogo e o funcionamento em execução.
- **RF-005**: Manter o arquivo fornecido e registrar eventuais adaptações necessárias à integração.

## Critérios de sucesso

- **CS-001**: Todos os bancos existentes identificados na cena principal usam o modelo fornecido e estão apoiados no cenário.
- **CS-002**: Os bancos permanecem acessíveis e não introduzem obstruções perceptíveis nos percursos adjacentes.
- **CS-003**: As funções de uso existentes continuam operantes nos bancos afetados, verificadas em execução.

## Premissas

- O arquivo GLB em `TripoAi/banco` é a referência visual para todos os bancos existentes da ilha.
- A troca não altera as regras de comportamento dos personagens nem acrescenta novos bancos.
