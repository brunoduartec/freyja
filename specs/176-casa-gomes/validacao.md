# Validação — 176

**Data** 09/12/2026 · Unity 6000.3.25f1, cena `Ilha_Principal`, ilha v3

## Executado

- Gerador da v3: a casa entra no lote dos Gomes (7,6 × 9,0 m) e cabe com
  escada e varanda. A L3 fica no lote, desativada.
- Play Mode, `CharacterController` do jogador andando 2 m/s: 31 trechos,
  todos passaram. Entra pela porta baixa, circula no depósito, entra no
  banheiro e sai. Pela lateral direita, sobe a escada (altura 2,49 → 2,64 na
  varanda) e passa pela varanda. Entra na sala, nos dois quartos, volta,
  desce e sai. A varanda tem 1,1 m livres, sem aperto.
- Primeira rodada: uma cadeira fechava a porta do quarto de André. As
  cadeiras foram para as cabeceiras da mesa.
- Câmera do jogo (quadro real, `ScreenCapture`): fachada, depósito, sala,
  dois quartos, varanda, escada e a casa às 21h30 com as duas janelas
  acesas (sala e depósito). A posição da câmera foi fixada à mão.
- Alternância ida e volta (`Freyja/Casa Gomes 176/…`): troca casa e luzes
  e grava a escolha no `layout.json`.
- Vistas de cima dos dois pisos (`evidencias/vista-cima-*.png`) conferem
  com a página 11 dentro de 0,9 m.
- Compilação sem falha. Console sem erros do projeto. Aparecem dois avisos
  de fora do projeto: o pacote UnityGLTF sem `.meta` no cache de pacotes, ao
  atualizar os assets, e `clock_regressed` dos NPCs, porque o teste voltou o
  relógio de 21h30 para 10h30.

## Divergências da planta

- Janelas no meio dos painéis de 1,8 m. A da sala fica em y 0,9 (planta
  1,35); a do quarto de Vítor, em y 4,5 (planta 4,05); a do quarto de André,
  em y 4,5 (planta 4,05).
- Portas dos quartos em x 1,8 e 3,6 (planta 2,0 e 3,4), com vão de 0,98 m da
  `divisoria_vao`.
- Porta baixa com o vão de 1,1 m da `parede_porta` do kit (planta 0,98).
- A mesa ganhou duas cadeiras, que a planta não mostra.
- Do catálogo da 152 entraram cabideiro e barril.
- Piso 0,15 m acima do lote, com um degrau na porta baixa.

## Não verificado

- Percurso com teclado e mouse e câmera girada livremente.
- Navegação de moradores. A v3 não tem rede própria.
- Interação com o prego e com as portas (fora desta entrega).
