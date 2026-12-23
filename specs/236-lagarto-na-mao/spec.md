# 236 · C05 “O lagarto rosa”

*22/12/2026 · Aprovada em 22/12. Continua o [plano de cinematics](../../PLANO-CINEMATICS.md) depois da E02 ([232](../232-caio-na-horta/spec.md)), que ainda aguarda avaliação.*

Na horta, ao lado de Caio, Nilo estende a mão e o lagarto sobe nela. A partir daí o jogador carrega o animal e precisa descobrir quem precisa dele. A entrega em si fica para a C06.

## A cena (12 s, pode ser pulada; a proposta previa 9 s)

| Plano | O que se vê | Fala |
| --- | --- | --- |
| 1 · close | Uma folha do canteiro treme e o lagarto sai de trás dela | — |
| 2 · médio | Nilo se ajoelha e estende a mão. Caio, ajoelhado ao lado, para e olha | — |
| 3 · close | O lagarto cheira os dedos, sobe pela mão e vai até o ombro | Caio: “Comigo ele nunca subiu.” |
| 4 · médio | Os dois já de pé. Caio olha para o lagarto; Nilo, para Caio | Caio: “Ele não é meu. Dizem que ele só sossega na mão certa.” |

## O que entra

1. **Pegar com E.** A ação “Pegar o lagarto” aparece perto dele, na horta, desde a chegada de Caio até as 18h. Antes disso, enquanto ele passeia pela ilha, não há ação.
2. **Cena disparada por ação.** Hoje as cenas começam por lugar, hora ou cena anterior. O sistema passa a aceitar também uma ação do jogador, o que servirá à C06.
3. **No ombro.** Depois da cena, o lagarto fica no ombro de Nilo, visível na câmera do jogo. As mãos ficam livres para conversar, examinar e sentar. O lagarto do canteiro some no mesmo instante: nunca há dois.
4. **Caderno.** Fato: “O lagarto rosa subiu na minha mão.” Depoimento de Caio: a segunda fala. Próximo passo: “Descubra quem precisa do lagarto.” Pular a cena registra o mesmo.
5. **Caio depois disso.** A resposta “Dando comida pro lagarto” deixa de valer. Entra: “Você não vai levar comida pra ele?” “Agora ele está com você. Cuida dele.”
6. **Pôr do sol.** Às 18h, o lagarto que não foi entregue deixa Nilo e volta à horta. No dia seguinte pode ser pego de novo ali, das 6h às 18h, sem repetir a cena. Quem não o pegou no primeiro dia também o encontra lá, e a cena toca sem Caio e sem as falas dele.

A subida usa o andar que o lagarto já tem, guiado por código da mão ao ombro. Os gestos de Nilo são clipes existentes. Se a subida não convencer no close, uma animação própria no Blender vira um pedido à parte.

## Decisões a aprovar

- **As falas.** “Ele não é meu” prepara a revelação da M04 sem citar Maura nem dizer que houve uma dona.
- **No ombro**, e não na mão ou só no caderno.
- **Volta à horta às 18h.** A bíblia de mecânicas já traz isso como proposta a confirmar.

## Fora do escopo

Entregar o lagarto, a cura, a fuga e o destino do animal (C06). Até lá, o jogador o carrega sem ter a quem dar. O painel de entrega já existe, mas segue desligado.

## Aceite (Play Mode, `Ilha_Principal`)

- Depois da C04 vista, pulada ou sem câmera, o jogador pega o lagarto na horta e a cena toca uma vez. Pulada, deixa o mesmo estado.
- Perto de Caio, do rastro e do lagarto, a tela mostra uma ação por vez e dá para alcançar as três.
- No ombro, o lagarto acompanha andar, correr, sentar, conversar e entrar em casas, sem atravessar a cabeça de Nilo.
- Às 18h ele volta à horta. Reiniciar zera tudo.
- Nenhum texto cita Maura, possessão ou o nome de quem precisa dele.
- C01 a C04, a E02 e a volta da M01 continuam funcionando.
- Testes cobrem quando ele pode ser pego, a posse e a volta às 18h. Console sem erros novos.
