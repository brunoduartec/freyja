# Créditos de áudio — Freyja

Arquivos em `Freyja/Assets/_Project/Audio/`. Baixados em 21/12/2026 (spec 228). Recortes, loops e normalização feitos no projeto.

## Obrigatórios na tela de créditos (CC-BY 4.0)

- **"Intervention"** by Scott Buckley – released under CC-BY 4.0. www.scottbuckley.com.au — `Musica/Caderno_Intervention_SemMelodia.mp3`, `Musica/Luto_Intervention.mp3`. <https://www.scottbuckley.com.au/library/intervention>
- **"Investigation Theme"** by onemansymphony (OpenGameArt), CC-BY 4.0 — `Musica/Investigacao_InvestigationTheme.mp3`. <https://opengameart.org/content/investigation-theme>

## CC0 (crédito opcional)

| Arquivo | Origem | Autor |
| --- | --- | --- |
| `Musica/Titulo_SpookyWaltz.ogg` | [4 Music Box Tracks](https://opengameart.org/content/4-music-box-tracks) | Aureolus_Omicron |
| `Musica/Revelacao_UnsolvedInvestigation.ogg` | [Unsolved Investigation](https://opengameart.org/content/unsolved-investigation) | isaiah658 |
| `Musica/Noite_Mysterious.wav` | [Mysterious](https://opengameart.org/content/mysterious) | nene |
| `Ambiente/Gaivota_1–5.wav` | [Solo Seagull Sound Effects](https://opengameart.org/content/solo-seagull-sound-effects) | rango-mango |
| `Itens/Lapis_Escrever.wav` | [Pencil Sounds](https://opengameart.org/content/pencil-sounds) | antumdeluge |
| `Interface/Navegar_*`, `Confirmar`, `Voltar`, `Abrir` | [Interface Sounds](https://opengameart.org/content/interface-sounds) | Kenney (kenney.nl) |
| `Interface/Livro_*`, `Itens/Item_*.ogg`, `Itens/Madeira_Ranger.ogg` | [50 RPG Sound Effects](https://opengameart.org/content/50-rpg-sound-effects) | Kenney (kenney.nl) |

## Sonniss GDC 2026 Game Audio Bundle (royalty-free, sem atribuição obrigatória)

Licença: <https://sonniss.com/gdc-bundle-license/>. Proibido uso para treino de IA. Arquivos obtidos do espelho `sonniss-gdc-2026-game-audio-bundle-normalized` no archive.org, porque o site oficial bloqueia download fora do navegador.

| Arquivo | Biblioteca | Fornecedor |
| --- | --- | --- |
| `Ambiente/Mar_Dia.wav` | Rocky Coast of Norway (Soft Waves Cliffs) | Just Sound Effects |
| `Ambiente/Mar_Noite.wav` | Rocky Coast of Norway (Medium Waves at Pebble Beach) | Just Sound Effects |
| `Ambiente/Campo_Vento.wav` | Highlands of Norway (Meadow Pipits, Wind) | Just Sound Effects |
| `Ambiente/Cais_Agua.wav` | Public Spaces – Storms, Lakes, Parks (Lake Dock Water Ripples) | Epic Stock Media |
| `Ambiente/Noite_Grilos.wav` | East Coast America Vol. 1 (Forest Crickets) | 344 Audio |
| `Ambiente/Tempestade.wav` | Back Garden Storm | InMotionAudio |
| `Ambiente/Trovao.wav` | Public Spaces – Storms (Texas Rain Thunder) | Epic Stock Media |
| `Ambiente/Trovao_Rumor.wav` | Interior Wind Rain and Storms | Jake Fielding |
| `Ambiente/Sino_Longe.wav`, `Sino_Perto.wav` | Church Bells | Ivo Vicic |
| `Interface/Pagina_Virar.wav`, `Pagina_Folha.wav`, `Mapa_Desdobrar.wav` | Paper Foley | Cinematic Sound Design |
| `Interface/Livro_Folhear.wav` | Antique Books | 344 Audio |
| `Interface/Negar.wav`, `Eventos/Pista_Revelar.wav` | System & UI Feedback Elements | Cinematic Sound Design |
| `Eventos/Caixinha_1–3.wav`, `Caixinha_Corda.wav` | Music Boxes | Sonic Bat |
| `Eventos/Tensao_Braam.wav`, `Revelacao_Acorde.wav` | Ultra Transitions & Impacts | Cinematic Sound Design |
| `Musica/Tensao_Drone.wav` | Emotion and Magic | Alexander Kopeikin |
| `Itens/Item_Bolsa.wav` | Fantasy Game 2 | Epic Stock Media |
| `Itens/Item_Trinco.wav` | HD Lock and Mechanism | Epic Stock Media |

## Feitos no projeto

- `Passos/Passo_*.wav` (Madeira, Pedra, Areia, Terra e Grama, cinco variações cada): sintetizados por `Source/Audio/passos.py`, sem gravação de terceiros. Provisórios: para trocar por gravações, usar os mesmos nomes.
- `Musica/Caranguejos_Corrida.wav` (missão dos caranguejos, spec 243): composta e sintetizada por `Source/Audio/caranguejos.py`, sem gravação de terceiros. Provisória: para trocar, usar o mesmo nome.
- `Eventos/Grito_Longe.wav`: feito por `Source/Audio/grito_longe.py` a partir de `Eventos/Grito.wav`.
- Sons das missões M01 a M09 (spec 243, em `Eventos/`): sintetizados por `Source/Audio/missoes.py`, sem gravação de terceiros. Provisórios: para trocar por gravações, usar os mesmos nomes.
