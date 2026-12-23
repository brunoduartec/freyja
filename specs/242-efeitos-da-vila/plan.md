# 242 · Plano

*Só arquivos novos e duas mudanças pequenas no que existe, para não cruzar com a 241 (interface) nem com a 239 (pintura das paredes).*

## Etapa 1 · Casas fechadas

- **O que esconder.** `Freyja/Casas/Refazer interiores ocultos` (21 s) desenha cada casa fechada em 144 direções e separa a casca do interior pela parte da peça exposta para fora. O interior vai para duas listas na `BuildingReveal`: `Concealed` (690 peças), que a câmera fixa do jogo não mostra, e `Distant` (247), que só se percebe de perto. A folha da porta conta como aberta, porque abre em cenas.
- **Por que duas listas.** As janelas são abertas: só 105 das 3.298 peças não aparecem de ângulo nenhum. Pisos e divisórias barram o sol que entra pela janela, por isso só somem de longe.
- **Quando esconder.** `ClosedHouses`, criado pela `CaisCameraRig`, decide antes de cada quadro. A casa está aberta com Nilo dentro ou na soleira, com o corte em andamento ou com a câmera dentro dela. Cenas em perspectiva, de perto, também mostram tudo.
- **Como esconder.** Um `LODGroup` por casa. `forceRenderingOff` e as sombras já são disputados pelo corte das casas, pela janela circular e pelas cenas. O grupo é um canal separado e não altera o que eles guardam.
- **Luzes internas.** Acesas perto, porque a janela mostra o clarão. Apagadas quando um metro ocupa menos de 4% da altura da tela, como no título e nas vistas do mirante.
- **Comparar.** `Light Closed Houses`, na câmera principal, desliga tudo com o jogo rodando.

## Etapa 2 · Fumaça

- **Fora das casas.** Um só `ChimneySmoke` na cena cuida das dez chaminés e copia a visibilidade de cada uma. Filha da casa, a fumaça aumentaria o tamanho que o corte e a janela circular calculam, e vizinhos sumiriam sem motivo.
- **Tufos no shader.** Uma malha, um material, `_FreyjaWind` e as cores das nuvens. Cada tufo sabe quando nasceu: parar só afeta os que ainda vão nascer, e recomeçar espera os antigos sumirem.
- **Nilo livre.** Tufos entre a câmera e Nilo encolhem num raio de 3 m, que inclui quem conversa com ele.
- Quem cozinha: `NpcActivityController.CurrentActivitySnapshot` executando no ponto `vida_conservas`, `vida_cozinha` ou `vida_massa`. As outras sete seguem `CoastalDayNight.VisualHour`.
- `Freyja/Casas/Refazer fumaça das chaminés` põe a chaminé da padaria sobre o forno, com a peça das outras casas, e liga cada chaminé ao cozinheiro ou às refeições.

## Etapa 3 · Fogo

- Forno, fogões e velas com chama em cartões e brasa emissiva. A luz do forno e a das velas tremulam por um componente que só muda a intensidade. `ClosedHouses` continua dono de ligar e desligar.

## Riscos

- Móvel novo não some até refazer a lista, o que só custa desempenho. Parede, janela ou porta que mudar de lugar exige refazer, senão pode faltar um móvel visto de fora.
- A pintura da 239 mexe nas paredes. Refazer a lista depois de cada etapa dela.
