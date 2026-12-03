# Especificação: ícones e layout da barra de reprodução na aba Template

**Branch**: `140-template-ui-icones`  
**Data**: 2026-12-02  
**Estado**: implementada e integrada à `main` (commit `e0bc3ffa`); validação visual confirmada pelo usuário na prévia

## Contexto

Na aba Template do Studio, os botões de modo da prévia (Mover, Girar, Tamanho, Ajustar pivô) e de vista (Vista da mão, Vista do corpo) eram textuais e ocupavam espaço excessivo. Além disso, a barra de reprodução ficava distante da área 3D, porque a grade da coluna estendia as linhas da barra ao espaço disponível.

## Cenários e testes

### 1. Controles da prévia com ícones (P1)

Ao usar a aba Template, o usuário identifica os modos e as vistas da prévia pelos ícones, sem depender de texto nos botões.

**Aceite**: abrir a aba Template; verificar que cada um dos seis botões exibe um ícone, tem `aria-label` com o nome original e mostra o nome como dica ao passar o cursor.

### 2. Barra de reprodução junto ao viewport (P1)

A barra de ferramentas fica logo acima da área 3D e a barra de reprodução logo abaixo, sem espaço vazio.

**Aceite**: em 1300×650 e 1440×900, medir a distância entre a área 3D e a barra de reprodução e confirmar que ela é pequena e que os botões têm o mesmo tamanho.

## Requisitos

- **RF-001**: Os botões de modo e vista da prévia usam ícones SVG, com nome acessível preservado.
- **RF-002**: Os botões da barra de ferramentas têm tamanho uniforme.
- **RF-003**: A coluna da prévia não estica a barra de ferramentas nem a de reprodução.
- **RF-004**: Os comportamentos dos botões (modo de transformação, vistas) permanecem os mesmos.

## Critérios de sucesso

- **CS-001**: Os seis botões têm ícone e rótulo acessível.
- **CS-002**: A barra de reprodução fica imediatamente abaixo da área 3D em ambas as resoluções verificadas.
- **CS-003**: Sem erros de página ao carregar a aba.

## Premissas e limites

- A validação automatizada usa o Studio sem Unity aberto; a área 3D não carrega o personagem nesse modo, então a prévia com modelo não foi observada pelo teste.
- Esta spec documenta uma entrega já feita; as tarefas abaixo registram a evidência.
