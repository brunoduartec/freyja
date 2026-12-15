# Diálogo em coluna com câmera isométrica

**215-dialogo-coluna** · 15/12/2026 · Aprovada e implementada em 15/12/2026, aguardando avaliação. Ver [validation.md](validation.md)

Pedido: definir como os diálogos aparecem na nova perspectiva, com referências, usando a ilha nova.

Hoje a conversa troca a vista isométrica por um close em perspectiva, com legenda no rodapé, e cada resposta substitui a anterior. A proposta mantém a vista da ilha e reúne as falas numa coluna à esquerda.

![Simulação com Ivo na ilha nova](simulacao/ivo-coluna.jpg)

*Simulação sobre uma captura da `Ilha_Principal`, com falas existentes do Ivo. A interface ainda não foi implementada.*

## Cenários de aceite

1. **Entrar e sair (P1).** Ao iniciar a conversa, a câmera aproxima suavemente e leva a dupla para a área livre à direita. Projeção, inclinação e rotação horizontal não mudam, e o giro manual fica bloqueado. Ao encerrar, a vista volta ao zoom e à rotação anteriores, inclusive dentro da venda.
2. **Ler (P1).** A fala nova entra na base da coluna. As anteriores sobem, escurecem e podem ser roladas até o início da conversa atual. A fala mais recente mostra o retrato de quem fala.
3. **Escolher (P1).** As perguntas numeradas ficam abaixo da última fala. Mouse, setas com Enter e teclas numéricas selecionam. Perguntas já feitas continuam disponíveis com menos destaque. “Mostrar pista” e “Encerrar” ficam separadas das perguntas.
4. **Investigar (P2).** Depoimento e observação têm caixas de aparência diferente, também identificadas por texto. A fala que gera uma anotação exibe “Registrado no caderno”.

## Requisitos

- **RF-01** Aplicar a Nuno, Luana e Ivo, sem alterar falas nem as condições que liberam perguntas.
- **RF-02** A coluna ocupa até um terço da largura em 16:9. Nenhum dos dois interlocutores fica atrás dela.
- **RF-03** Se uma construção esconder um interlocutor, ajustar o enquadramento sem girar a vista. Se isso não bastar, registrar o caso para avaliação.
- **RF-04** Os retratos vêm dos modelos 3D atuais, com fundo e luz uniformes. Nenhuma geração paga.
- **RF-05** Usar a fonte e as cores do caderno e do inventário. Respeitar o tamanho de legenda configurado, de 100% a 140%.
- **RF-06** Mostrar uma pista e receber a reação do morador acontece na mesma coluna. O seletor de pistas mantém a tela atual.
- **RF-07** Rotinas pausadas na conversa continuam sendo retomadas ao sair.

## Critérios de sucesso

- Em Play Mode na ilha nova, completar as conversas com os três moradores, incluindo as três perguntas do Ivo, sem erros novos no Console.
- Em 16:9 e 4:3, com legenda a 100% e 140%, a fala atual e todas as ações ficam legíveis e acessíveis sem cobrir a dupla.
- Repetir a conversa nas quatro rotações de 90° e conferir que zoom e rotação são restaurados.
- Conferir uma conversa dentro da venda. Bento ainda não tem falas, então um dos três moradores é posicionado ali só durante o Play Mode, sem salvar a cena.
- Entregar capturas reais do Nuno no cais, do Ivo e da venda para avaliação.

## Fora de escopo

Falas novas, diálogo do Bento, balões de ambiente, dublagem, expressões faciais e mudança na entrega de provas, que continua com o close atual. O close fica preservado no código para essa tela.

## Decisão anterior afetada

A [spec 064](../064-dialogo-legenda/spec.md), aceita em 19/11/2026, definiu legenda no rodapé e os dois rostos visíveis, com Firewatch como referência. Ela foi feita para a câmera de ombro. Aprovar a 215 substitui essa apresentação nas conversas, e o rosto do morador passa a aparecer no retrato.

Referências e motivos em [referencias.md](referencias.md).
