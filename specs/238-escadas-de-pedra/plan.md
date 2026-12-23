# 238 · Plano

*23/12/2026. Bruno aprovou a execução até o final; as paradas entre etapas viram conferência interna, com capturas.*

## Conferido na cena, diferente da spec

- `trilha_oeste 3` está desligada desde 18/12 (3832874c). A trilha continua pintada e transitável e a spec a cita, então ela volta em pedra. Desfazer é desligar um objeto.
- Os 14 muros da casa da Teresa também estão desligados: o platô virou encosta. **Não há muro a refazer ali.** A etapa 4 cobre Horta (sul e norte), Oficina e Salão.
- `EncostaMina_Terreno.asset` tem 513 amostras: 29 cm em x e 37 cm em z.

## Desenho

- **Fonte única:** `Source/Blender/Escadas/lances.json` (pé, topo, largura, tipo, espelhos, musgo, aberturas, patamares) e `muros.json`. O gerador e o menu do Unity leem os mesmos números.
- **Rampa contínua.** O piso vai em linha reta do chão do pé ao chão do topo. Com N espelhos de altura `h = desnível/N`, o degrau k (1…N) tem o topo em `pé + (k − ½)·h` e ocupa de `(k−1)/N` a `k/N` do comprimento. A sola nunca difere mais que `h/2` (~9 cm) do degrau, e não há ressalto de colisão nas pontas.
- **Terreno:** só desce, e só sob a pedra, até `rampa − 0,20 m`. Backup do asset antes.
- **Mureta que segura barranco:** onde o terreno ao lado passa da capa, ela sobe junto.
- **Peças por lance:** `Escada_<id>`, `Mureta_<id>` (ou borda, nas trilhas), `Patamar_<id>_pe|topo` e `COL_Escada_<id>`. Tudo filho de `Escadarias`, com o lance antigo desligado.
- **Referencial:** origem no pé, +Y do Sculta para o alto do lance, +X à direita de quem sobe. No Unity, +Y vira +Z local e +Z vira +Y.

## Divisão

| Papel | Faz | Editor |
| --- | --- | --- |
| Limpeza | capturas e medidas de antes, etapa 1 | sim, primeiro |
| Escadas | gerador, patamares, FBX, prévia no Blender sobre o terreno exportado | não |
| Muros | gerador dos muros, FBX, prévia | não |
| Montagem | menus `Freyja/Escadas`, terreno, grama, malha de navegação, Play Mode | sim, depois da limpeza |
| Validação | aceite independente | sim, por último |

O Editor tem um dono por vez. O orquestrador confere cada entrega nas imagens antes de passar adiante.

## Decidido na montagem

- **`acesso_horta 0`:** lance novo de 13 degraus. A mureta do piloto fechou o barranco por onde a Horta se ligava ao Largo, à Praia e ao Cais; ele sai de um vão nessa mureta e devolve as três rotas.
- **Atalhos fora das escadas:** Igreja → Horta (64 → 80 m), Mirante (48 → 64 m) e Oficina → Mirante (61 → 74 m) subiam o barranco e entravam no lance do mirante pelo lado. Agora vão pelas escadas. Ficou assim de propósito.
- **Muretas abertas ou encurtadas** em `rota_fundos 1`, `largo_igreja 1` e `largo_norte 1`, onde fechavam passagem entre terraços.
- **Parapeito dos muros (36 cm)** continua transponível por Nilo, que sobe até 40 cm, como nos muros antigos.
- **Topo sem patamar** (`igreja_ruina 0`, `largo_norte 2`, `trilha_leste 0`, `acesso_horta 0`): o chão em volta da última pedra desce até ela (`rebaixo.soleira` em `lances.json`). A faixa lateral é de 0,1 m; com 0,4 m a encosta ao lado de `largo_norte 2` ficava íngreme e Igreja → Largo ia de 30 para 45 m. Hoje são 29 m (36 m antes da 238).
- **Chão da cinemática:** sob a pedra, `CinematicTake.Ground` usa a rampa (`stairRamps`) em vez do terreno rebaixado.
- **Escada do mirante** (anterior à 238) recebeu a mesma rampa em 23/12: `COL_Mirante_Rampa`, separada do piso e registrada por `RegisterRamps`. Medidas nas quatro últimas linhas de `percurso-final.tsv`.
