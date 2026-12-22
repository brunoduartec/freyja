# 228 · Áudio envolvente

*Aprovada em 21/12/2026 ("baixe e implemente tudo"); implementada no mesmo dia. Base: [levantamento](../../docs/audio/levantamento-audio-gratuito.md) e GDD §áudio.*

## Objetivo

O jogador deve sentir a ilha viva e desconfiar dela. O ambiente vem primeiro. A música entra em momentos de pensamento e de perigo. Menus e itens soam como papel, madeira e tinta, materiais do caderno de Nilo, e não como bipes digitais.

## Princípios

1. **Música ambiente sempre baixinha.** De dia toca o piano de *Intervention* sem melodia, e à noite *Mysterious*, sempre a 14% do volume. A música só cresce em momentos de pensar, confrontar ou revelar. *(Ajuste de 21/12, a pedido do usuário: o mar estava alto demais e faltava música de fundo. O mar baixou para 0,30 de dia e 0,28 à noite, e o cais para 0,30.)*
2. **A tensão começa no ambiente.** Antes do drone, o mundo falha: as gaivotas param, o mar recua e o sino toca fora de hora.
3. **Toda descoberta tem som próprio.** Anotar uma pista é o som mais reconhecível do jogo.
4. **Menus abafam o mundo sem desligá-lo.** Com o caderno ou a pausa abertos, o ambiente continua com filtro passa-baixa e volume menor.

## Camadas

| Camada | Conteúdo | Comportamento |
| --- | --- | --- |
| Ambiente | Mar, vento, gaivotas, galinhas, sino; tempestade na abertura | Muda com a hora (226) e a zona (cais, largo, igreja). Fica mais vazio à noite. |
| Música | Faixas por estado (tabela abaixo) | Transição de 2–4 s entre estados. Baixa durante o diálogo. |
| Interface | Menus, caderno, mapa, diálogo | Sons secos e curtos de papel e madeira, com leve variação de pitch. |
| Itens | Pegar, examinar, entregar, pista nova | Som do material do objeto, mais um selo sonoro quando vira pista. |

## Música por estado

| Estado | Faixa | Licença |
| --- | --- | --- |
| Título e pausa | *Spooky waltz* de *4 Music Box Tracks* (Aureolus_Omicron, OpenGameArt; link a confirmar) | CC0 |
| Caderno e mapa (pensar) | [Intervention, mix sem melodia](https://www.scottbuckley.com.au/library/intervention), de Scott Buckley | CC-BY 4.0 |
| Investigação ativa (assunto condicional, confronto) | [Investigation Theme](https://opengameart.org/content/investigation-theme) | CC-BY 4.0 |
| Revelação, lagarta certa, fim de ato | [Unsolved Investigation](https://opengameart.org/content/unsolved-investigation) | CC0 |
| Noite e possessão | [Mysterious](https://opengameart.org/content/mysterious) (nene) | CC0 |
| Pôr do sol com morte, game over | Trecho de *Intervention* com melodia | CC-BY 4.0 |

## Sons de menu e itens

| Evento no jogo | Som | Fonte |
| --- | --- | --- |
| Navegar opção (título, pausa, diálogo) | Clique de madeira suave | Kenney *Interface Sounds* (CC0) |
| Confirmar e voltar | Clique mais grave e clique abafado | Kenney *Interface Sounds* |
| Abrir e fechar o caderno; trocar aba | Livro abrindo, livro fechando, página virando | Kenney *RPG Audio* (CC0) |
| **Pista anotada** (`RegisterObservedClue`) | Lápis riscando, mais uma nota grave de caixinha de música | Freesound (CC0) e uma nota das *Music Box Tracks* |
| Confrontar duas peças | Duas páginas batendo e um acorde curto | Kenney e Sonniss |
| Mapa e minimapa (G) | Papel desdobrando e dobrando | Sonniss ou Freesound |
| Objetivo novo, nome do lugar | Sino de mão distante | Freesound (CC0) |
| Pegar item | Som do material: madeira, metal, pano ou vidro | Kenney *RPG Audio* e *Impact Sounds* |
| Examinar (inspeção ampliada) | Lupa ou objeto girando, com o mundo abafado | Sonniss |
| Entregar a lagarta: certa ou errada | Respiro com acorde que se resolve / passos leves que fogem | Sonniss e Freesound |
| Pôr do sol (DayEnd) | Sino da igreja lento e o mar recuando | Freesound e Sonniss |

Os ambientes e a tempestade usam gravações do Sonniss GDC 2026 e substituem os cinco arquivos de `Audio/Provisorio/`.

## Implementação

- `Scripts/Audio/FreyjaAudio.cs` é o motor: a cada quadro recebe pedidos de ambiente e música e faz o fade de quem não foi pedido. Tem passa-baixa no ambiente, abaixa a música na conversa, toca sons curtos com variação de pitch e guarda o volume de Música, Ambiente e Efeitos em `PlayerPrefs`, ajustável nas Configurações. Não usa `AudioMixer`, porque a Unity não cria esse asset por código.
- `Scripts/Prototype/IslandAudioDirector.cs` entra sozinho na cena com `CaisSessionController`, lê o estado de menus, caderno, conversa, inventário, relógio, interiores e viradas do dia e escolhe o som. Os scripts existentes só expõem propriedades de leitura.
- `Resources/Audio/FreyjaAudioLibrary.asset` é gerada pelo menu Freyja/Áudio/Atualizar biblioteca, que também ajusta a importação (streaming nos loops longos). O teste está em Freyja/Áudio/Teste rápido em Play Mode.
- A abertura usa `Tempestade`, `Trovao` e `Mar_Dia` no lugar dos provisórios. O galo continua provisório, porque o pacote não tem galo.
- Arquivos em `Audio/{Musica,Ambiente,Interface,Itens,Eventos}`; créditos em `CREDITOS-AUDIO.md`.

## Aceite

- Uma volta de 5 minutos em Play Mode passa por título, exploração, diálogo, caderno, pista nova, mapa e pôr do sol, e cada momento tem som correspondente.
- Nenhum som de interface passa de 0,5 s; a pista anotada se distingue de olhos fechados.
- Os cinco provisórios foram trocados. Toda faixa com CC-BY aparece nos créditos.
- O Console fica sem erros e não há cortes de loop audíveis no ambiente.

## Fora do escopo

Vozes e balbucio dos moradores, música composta sob encomenda, FMOD/Wwise e áudio espacial avançado.

## Custo e riscos

Downloads gratuitos: Sonniss, cerca de 7,5 GB, fica fora do repositório e só entra o que for usado. Os pacotes Kenney são pequenos. Ler a licença de cada arquivo do Freesound antes de importar. As faixas CC-BY exigem a tela de créditos.
