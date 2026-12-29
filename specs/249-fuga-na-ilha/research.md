# 249 · Decisões de integração

Inspeção da main local em 332ffb92, sem execução do jogo.

| Evidência em Scripts/Prototype | Consequência |
| --- | --- |
| CampaignDirector.Sunset usa a mesma continuação após cura e morte. | Inserir a noite no bote nessa continuação só no dia 1. Preservar Bury e a virada dos outros dias. |
| CampaignDirector.BeginDay abre M05_TrintaEUm e, no quarto dia, CrossingMission antes da cena final. | Encadear a chegada depois da contagem e a partida antes da travessia. Evitar dois gatilhos concorrentes. |
| CampaignDirector.Ashore calcula 31 menos as mortes. CinematicTake substitui o marcador de terra. Lara e Breno passaram a noite a bordo. | Guardar a contagem do amanhecer como registro histórico. Mostrar os amigos desembarcando e atualizar a presença da polícia em separado. |
| HotelEscape usa RetratoRaul e HarbourMaster como base da dupla. | Reaproveitar cópias, quepes e proporções. Ninguém deve sumir da rotina da vila ou aparecer duas vezes como policial. Conferir cabo, mãos e pés com a arte final. |
| VoiceMission usa três pontos de escuta e GutterMission controla o cerco. PierMission confronta registro e aviso. | Manter a escuta distinguível dos passos e preservar a data do registro, mesmo se a conta atual for outra. |
| A branch playtest-lote-2 tem alterações próprias de luto e pistas. | Conferir a versão na integração. Preservar as reações presentes e uma transição direta quando não houver luto. Não importar a branch inteira como dependência. |

**A medir no Editor.** Cobertura real dos caixotes, rota pelos fundos, entradas de casas, abrigo da mina e pontos de espera da dupla. Se faltar cobertura, ajustar primeiro a posição e o trajeto. A cena só precisa mudar se isso não bastar.

## Medições em 27/12/2026

A cópia 249 usa a main com o hotel. A consequência da morte é registrada antes da ida ao bote. A conversa de luto específica do playtest continua na outra branch. O dia 2 abre com M05_TrintaEUm e só então os dois amigos saem do barco.

Na Ilha_Principal, o bote fica em (361,50 / −0,16 / −57,36). O abrigo público fica em (362,20 / 1,52 / −50,06). A pilha de caixas interceptou a linha de visão de um policial. Com o percurso iniciado no cais, a malha encontrou os dois lados do galpão, a escola e a aproximação das tábuas da mina. A primeira versão da ronda batia no banco do largo. Os pontos em (395 / 7 / −10,45) e (401,75 / 7 / −9,55) permitiram completar ida e volta. A distância máxima medida entre os agentes foi 2,07 m em 125 s de simulação.

Na casa dos Batista, medimos 14,5 m² navegáveis. O quarto apertado ou uma casa sem piso na malha ainda protege o jogador. Para a retomada após captura vale o último abrigo que comporte os três, com o cais como alternativa. A casa de Amélia ficou com 0 m² no ensaio anterior à autorização de entrada. Não extrapolar o resultado dos Batista para todas as casas.
