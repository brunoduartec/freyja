# Validação 216 · 16/12/2026

Unity 6000.3.25f1, `Ilha_Principal` em Play Mode, numa worktree sobre a `main` com a 217.

## Pontos medidos

Mesmo sorteio da spec, nas quatro rotações, com raios de 20 m (distância real da câmera). Cada caso é um ponto num ângulo.

| | Casos |
|---|---|
| Corpo encoberto por construção, sem relevo na frente | 450 |
| Janela abriu | 446 |
| Câmera de ombro já existente | 4 |
| Janela abriu, mas outro obstáculo ainda cruza um dos raios (quase sempre muro de arrimo) | 17 |
| Encoberto por relevo, fora do escopo | 92, dos quais 45 também têm casa na frente |

A contagem usa colisores e o estado da janela, não a leitura de pixels.

## Demais verificações

- **Voltas completas** em quatro casas, a 45° e 135°, a 2,5 m/s: rampas de 0,3 s, sem piscar. O único corte seco ocorreu ao atravessar o galinheiro, quando entra a câmera de ombro.
- **Conversas** com Nuno (45°) e Ivo (135°) atrás de casas: os dois personagens visíveis, mesmo ângulo, zoom da 215. A janela do morador fecha ao terminar.
- **Dia e noite:** [Batista](captures/batista.jpg), [Seixas](captures/seixas.jpg), [Igreja](captures/igreja.jpg), [noite](captures/noite.jpg), [Nuno](captures/conversa-nuno.jpg), [Ivo](captures/conversa-ivo.jpg).
- **Vídeos** com teclado simulado: [caminhada](captures/caminhada.mp4) e [entrada pela porta](captures/entrada-pela-porta.mp4), em que a janela cede lugar à revelação da 217.
- **Interior:** não aparece nas capturas. Móveis, vidros e moradores dentro da casa saem junto no recorte.
- **Restauração:** nenhum renderizador com material, visibilidade ou sombra alterados após fechar.
- **Custo** no Editor, 879 × 442: mediana de 6,16 ms fechada e 6,44 ms aberta (+0,28 ms). A primeira abertura de uma casa custou 4 a 11 ms, uma vez.
- **Console:** sem erros do jogo. Um erro da busca do próprio Editor e um aviso de relógio causado pelo teste ao forçar o horário.
- **Testes do Editor:** 11 de 328 falham, as mesmas falhas registradas antes da 215.

## Limites

Atrás de barrancos o personagem continua escondido e a janela não abre, pois mostraria só terra. Isso aparece no fim do vídeo da caminhada. Não testados: build, controle físico e rotação livre com a janela aberta.
