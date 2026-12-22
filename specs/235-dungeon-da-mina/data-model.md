# Estados e persistência

| Estado sugerido | Valores | Uso |
|---|---|---|
| Progresso da barricada | Fechada ou aberta | Aberta persiste ao retornar durante a campanha. Uma nova partida começa fechada. |
| Pé de cabra | Quantidade no inventário | A interação exige quantidade positiva. O uso abre a passagem de forma permanente e mantém a ferramenta. |
| Mapa da mina | Consultado ou pendente | Adiciona a planta ao caderno uma vez. A imagem original fica intacta. |
| Marcos descobertos | Lago, ligação norte, ramal inundado e Câmara dos Veios | Acrescenta somente os marcos observados à cópia no caderno. Descobertas anteriores à coleta aparecem quando a planta é obtida. |
| Pistas dos minerais | Observação, nota e dedução registradas individualmente | Cada registro tem identificador estável. A dedução requer evidências e o texto final aprovado. |
| Intensidade dos cristais | Brilho ambiente e modulação local | Derivada do estado narrativo disponível. Efeito visual transitório sem estado de campanha próprio. |

Usar a persistência da campanha que já atende aos itens e ao caderno. Registrar abertura e alteração visual num único acionamento, com proteção contra duplo input. Reiniciar diálogos ou recarregar área não recria o bloqueio durante a partida.
