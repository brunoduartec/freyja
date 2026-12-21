# Levantamento de áudio gratuito — Freyja (21/12/2026)

Proposta, não decisão. Nada foi baixado. Base: GDD §áudio (ondas, madeira do píer, vento e trabalho no cais situam o jogador, com mudanças pontuais nesses sons nos momentos de tensão) e os provisórios em `Audio/Provisorio/` (trovão, tempestade, galo, galo possuído, mar calmo).

## Direção sonora sugerida

- **Exploração (dia):** quase sem música. A ilha fala por ambiente: mar, gaivotas, vento, sino, galinhas, conversa distante.
- **Investigação (caderno, mapa, pista):** piano esparso ou cordas baixas, em loop curto e sem melodia marcada.
- **Tensão:** o ambiente "falha" (mar some, vento sobe, sino fora de hora) antes de entrar um drone grave. Música é a última camada.
- **Noite e tempestade:** drone, chuva, trovão e madeira rangendo.

## Regra de licença

| Licença | Uso | Observação |
| --- | --- | --- |
| CC0 / domínio público | Preferir | Sem crédito obrigatório. Registrar a origem mesmo assim. |
| CC-BY 3.0/4.0 | Aceitar | Crédito obrigatório na tela de créditos e em `CREDITOS-AUDIO.md`. |
| Licença própria do autor (itch.io, Sonniss, Pixabay) | Aceitar após ler o texto | Guardar cópia ou link da licença junto do arquivo. |
| CC-BY-NC, CC-BY-SA, GPL, Sampling Plus | Evitar | NC impede venda; SA e GPL contaminam o projeto. |

## Fontes

### Música

| Fonte | Licença | Por que serve |
| --- | --- | --- |
| [Unsolved Investigation](https://opengameart.org/content/unsolved-investigation) (isaiah658) | CC0 | Cinemático e sombrio; tema de caso ou revelação. |
| [Investigation Theme](https://opengameart.org/content/investigation-theme) (onemansymphony) | CC-BY 4.0 | Ambiente e suspense; bom para caderno e mapa. |
| [80s Mysterywave](https://opengameart.org/content/80s-mysterywave-music) | CC0, com stems | Stems permitem tirar camadas; estilo pode destoar. |
| [Scott Buckley](https://scottbuckley.com.au/library/using-this-music) | CC-BY 4.0 | Qualidade alta. Candidatas: *The Long Dark*, *Intervention* (tem mix sem melodia), *Computations in a Snowstorm*. Ele reivindica uso sem crédito. |
| [Incompetech](https://incompetech.com/music/royalty-free/faq.html) (Kevin MacLeod) | CC-BY 4.0 | Acervo enorme; reconhecível demais, usar com parcimônia. |
| [Seamless Moods Free](https://cormalvamusic.itch.io/seamless-moods-free) | Própria: uso comercial, crédito pedido | 4 loops de ambiente. |
| [Retro Mystery pack](https://livinggameaudio.itch.io/free-mystery-horror-videogame-music-pack-of-10-loops) | Própria: crédito opcional | 10 loops; conferir se combina com o tom. |
| [Música › mystery no itch.io](https://itch.io/game-assets/free/tag-music/tag-mystery) | Varia | Garimpo; ler a licença de cada pacote. |

### SFX e ambiente

| Fonte | Licença | Por que serve |
| --- | --- | --- |
| [Sonniss GDC 2026](https://bedroomproducersblog.com/2026/03/16/sonniss-gdc-2026-bundle/) | Royalty-free vitalício, uso comercial | ~347 WAVs (7,5 GB) de nível profissional. Os pacotes de anos anteriores também estão liberados. Ler [a licença](https://sonniss.com/gdc-bundle-license) antes. Melhor fonte para mar, vento, chuva, madeira e foley. |
| [Freesound](https://freesound.org) | Por arquivo (filtrar CC0 e CC-BY) | Gravações específicas: [porto com Angelus](https://freesound.org/people/arnaud%20coutancier/sounds/632223), [relógio de igreja e gaivotas](https://freesound.org/s/14633), [porto](https://freesound.org/s/436831). Licença não confirmada; checar na página. |
| [Kenney UI Audio](https://www.kenney.nl/assets/ui-audio) e [Interface Sounds](https://kenney.nl/assets/interface-sounds) | CC0 | 150 cliques e confirmações para caderno, mapa e diálogo. |
| [Pixabay](https://pixabay.com/service/faq/) | Licença Pixabay, uso comercial | Útil para preencher lacunas. Músicas podem gerar Content ID em trailers e streams. |
| Unity Asset Store (grátis) | EULA da Asset Store | [Unnerving Ambient Sounds](https://assetstore.unity.com/packages/audio/ambient/unnerving-ambient-sounds-horror-game-sound-effect-pack-30-sounds-170590), [Horror Ambient Sounds Pack](https://assetstore.unity.com/packages/audio/ambient/horror-ambient-sounds-pack-4151). Antigos, mas entram direto no projeto. |

## Lista de sons necessários

| Grupo | Sons | Onde procurar primeiro |
| --- | --- | --- |
| Ambiente da ilha | ondas na pedra, mar calmo, vento leve e forte, gaivotas, galinhas, galo | Sonniss, Freesound |
| Vila | sino da igreja (hora e Angelus), relógio, conversa distante, martelo na oficina, porta | Freesound, Sonniss |
| Cais | madeira do píer rangendo, corda, casco batendo, motor do barco | Sonniss, Freesound |
| Tempestade | chuva em telhado, trovão perto e longe, rajada | Sonniss (trocar os provisórios) |
| Passos | terra, pedra, madeira, areia, grama | Sonniss, Kenney (*Impact Sounds*, CC0) |
| Interface | abrir e fechar caderno, virar página, anotar pista, mapa, escolha de diálogo, objetivo novo | Kenney, Freesound |
| Tensão | drone grave, *stinger* de descoberta, sino fora de hora, galo possuído | Sonniss, Freesound, OpenGameArt |
| Animais | gato (miado e ronronar), pombos voando, lagarto | Freesound |

## Próximos passos propostos

1. Escolher 3–4 faixas de música para ouvir em jogo (sugestão: *Investigation Theme*, *The Long Dark*, *Intervention* sem melodia e *Unsolved Investigation*).
2. Baixar o Sonniss GDC 2026 fora do projeto e importar só os arquivos escolhidos para `Assets/_Project/Audio/`, em pastas `Musica/`, `Ambiente/`, `SFX/` e `UI/`.
3. Criar `CREDITOS-AUDIO.md` com arquivo, autor, link e licença de cada som.
4. Trocar primeiro os provisórios da tempestade e do galo (pendência da 221/222).
