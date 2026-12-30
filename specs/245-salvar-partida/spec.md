# 245 · Salvar e continuar a partida

*25/12/2026 · Aprovada em 25/12, com as duas recomendações. Pedido do Bruno em 25/12.*

Hoje nada da partida vai para o disco. Fechar o jogo ou voltar ao título apaga tudo, e o menu avisa isso. Com esta spec, o jogo se salva sozinho, e **Continuar** devolve Nilo ao mesmo dia, hora e lugar, com o mesmo caderno. Uma campanha de três dias passa a caber em várias sessões.

## Como funciona

- **Uma partida, salva sozinha.** Salva ao entrar registro no caderno, ao pegar item, ao pegar ou entregar o lagarto, ao fim de conversa ou cena, no começo de cada dia, a cada 2 min de exploração e ao sair pela pausa. Um sinal discreto aparece no canto.
- **Só em momento estável.** Durante conversa, cena, virada do dia ou travessia da mina, o save espera o fim. Quem fecha o jogo no meio volta ao último ponto estável.
- **A morte fica.** A vítima do pôr do sol é sorteada e gravada antes da cena. Fechar o jogo não troca nem salva ninguém (cânone v0.7, morte persistente).
- **Título:** `Continuar` vem primeiro quando há partida, com dia e hora ("Dia 2 · 14:20"). `Novo jogo` e `Reiniciar` pedem confirmação, porque apagam a partida. Ao sair, o aviso de perda dá lugar a "Partida salva".
- **Fim da partida:** o fracasso no terceiro dia (GDD: game over e reinício) e o epílogo apagam o save.

## O que é guardado

| Sistema | Estado |
| --- | --- |
| Tempo | hora, dia do calendário e dia da campanha |
| Nilo | posição e direção |
| Campanha | cenas e marcos já tocados, mortos, vítima sorteada |
| Lagarto | no ombro, no lugar do dia ou já usado |
| Eventos do mundo | por começar, em curso ou encerrados, com as pistas que deixaram |
| Caderno | registros com a hora original, próximos passos, hipótese, perguntas feitas, rostos, lugares do mapa |
| Inventário | itens e objetos já recolhidos |
| M01 e amigos | Lara já guiou; pistas já comentadas |
| Missões (30/12) | o que cada uma já resolveu, objetos pegos, tábuas, luz e vagonete da mina, água da bomba, lampiões, casas da festa |
| Conversa (30/12) | possuído sorteado, provas e palpites, quem já se apresentou, falas já ditas |
| Polícia e praia (30/12) | dupla em terra, avisada ou chamada; caranguejos e chapéu; marmita; pancada da chegada |

Desafio em andamento não é gravado: ele recomeça. O lagarto da M02, da calha e das comportas volta ao começo do percurso, e a fruta deixada no chão volta à bolsa. A dupla do continente recomeça a ronda longe de Nilo. Não se guarda a posição dos moradores. Ao carregar, cada um aparece onde a rotina o põe naquela hora, e Lara e Breno surgem ao lado de Nilo. Som, legenda e qualidade continuam nas preferências atuais.

## Segurança do arquivo

JSON com número de versão, na pasta de dados do usuário. A gravação usa arquivo temporário e troca, e guarda a cópia anterior. Se o arquivo estiver corrompido, o jogo tenta a cópia. Se ela também falhar, ou se a versão for desconhecida, o título avisa e oferece só `Novo jogo`, sem apagar nada até o jogador confirmar.

## Etapas (cada uma termina com avaliação)

1. **Guardar e devolver:** estado, arquivo, gatilhos e carga, com `Continuar` simples no título.
2. **Interface e bordas:** confirmações, sinal de salvo, arquivo corrompido, fim da partida.

## Aceite

- Salvar, fechar e continuar em seis pontos: M01 antes de Nuno, depois da C04 com Caio na horta, lagarto no ombro, manhã do dia 2 após uma morte, dentro de uma casa e dentro da gruta. Em cada um, tudo da tabela é igual antes e depois.
- Nenhuma cena já vista repete e nenhuma pendente se perde. Do ponto da C04, a partida segue até o dia 2.
- Fechar durante a cena da morte e continuar: morre a mesma pessoa.
- Arquivo cortado ao meio e versão desconhecida não travam o título.
- `Novo jogo` depois de `Continuar` começa limpo.
- Gravar não causa engasgo visível: até 2 ms no quadro. Testes de Editor e Play Mode sem falha nova.

## Fora desta spec

Vários espaços de save, save manual, nuvem, voltar a um dia anterior e guardar gestos ou posição exata dos moradores.

## Decidido em 25/12

1. **Um save automático só.** Três espaços permitiriam desfazer uma morte.
2. **Fracasso no dia 3 apaga a partida**, como no GDD.
