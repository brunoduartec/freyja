# Abertura do caderno e do mapa

**Estado:** aprovada pelo usuário em 2026-12-08.

## Experiência

Ao pressionar Tab ou M durante a exploração, o caderno fechado entra pelo rodapé. A capa gira pela lombada e revela as duas páginas. Tab abre o caderno na aba Perguntas e M abre o croqui. A proposta de duração inicial é 450 ms, com desaceleração antes de assentar.

A troca de aba ocorre com o caderno aberto, incluindo a ida ao mapa e a volta para Perguntas. Os textos e controles aparecem nas páginas ao fim da abertura. Esc segue disponível durante a animação.

## Requisitos

- Usar a capa e o miolo com a direção de arte da encadernação da spec 168.
- Pausar a exploração e o relógio no início da abertura. Liberar os controles do caderno depois de as páginas assentarem.
- Ao cancelar, devolver o controle ao jogador. Uma nova abertura sempre parte do caderno fechado.
- Preservar as pistas, a hipótese em edição e os marcos do mapa.

## Aceite

Em Play Mode, filmar ou capturar começo, meio e fim para Tab e M. Confirmar que a capa gira pela lombada, o conteúdo correto aparece e a troca de abas preserva o caderno aberto. Testar Esc durante a abertura e reabertura em 16:9 e 16:10.
