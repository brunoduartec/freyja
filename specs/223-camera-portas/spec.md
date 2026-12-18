# 223 — Cenário para a câmera isométrica fixa: fundação

**Status:** rascunho, aguardando aprovação · 18/12/2026
**Decisão (18/12):** câmera isométrica clássica **fixa** (45°, ortográfica, 35,26° de inclinação), sem giro em jogo. O cenário inteiro passa a ser composto para esse ângulo. Estudo e referências: artifact "Estudo de câmera" e `output/estudo-camera/`.

## Diagnóstico (Ilha_Principal, 17–18/12)
- **Portas:** 12 das 23 construções com interior mostram a porta a 45°. 6 ficam de lado (B2, Batista, Neves, Igreja, Oficina, Venda) e 4 de costas (Faria, Gomes, Moura, Padaria).
- **Chão escondido:** numa amostra a cada 1,5 m, 7% do chão caminhável fora dos interiores fica encoberto. O problema se concentra entre as casas, com 26–35% nas células piores:
  - casas altas (Neves/Costa);
  - cais (Marçal/Armazém/Gomes);
  - largo (Venda/Faria);
  - encosta da igreja.
- **O que mais encobre:** Igreja, Marçal, Gomes, Amélia, Marçal/Raul e Seixas.
- A amostra ignora árvores sem colisor e chão íngreme. É uma estimativa para comparar antes e depois.

## Regras de composição (entram no GDD, Direção visual)
1. A câmera olha do sudoeste. Só as faces sul (−Z) e oeste (−X) das construções aparecem.
2. Portas, pistas e pontos de interação ficam nessas faces, com o caminho chegando pela frente.
3. Nada importante fica logo a nordeste de algo alto. Rua ou ponto atrás de uma construção alta precisa de recuo ou de corte (216/218).
4. Subir para o norte e o leste afasta da câmera e fica bem visível. Evitar ruas e escadas que descem para longe dela.
5. As faces norte e leste quase não aparecem. Podem ter menos detalhe, mas sem buracos.
6. Sem giro, a orientação vem de marcos fixos (igreja, mar, píer) sempre num mesmo lado da tela.

## Esta entrega
1. **Câmera travada.** Tirar o giro por X/Z, analógico direito e botão do meio do mouse (`CaisSessionController`) e o giro automático na entrada (`AdjustOnEntry`). O painel F3 mantém o giro só para depuração.
2. **Auditoria no Editor.** Um menu gera um relatório com:
   - portas por face;
   - percentual de chão escondido por célula de 15 m;
   - pontos de rotina, de encontro e de interação encobertos;
   - o ranking do que encobre.
   O relatório é salvo como linha de base.
3. **GDD.** Registrar a decisão e as regras de composição.

## Roteiro das próximas specs (uma por região, cada uma avaliada antes da seguinte)
Em cada região: ajustar portas, girar, mover ou trocar construções, abrir ruas, mover pontos de rotina, revalidar os moradores e fazer capturas antes e depois. A spec de cada região decide entre ajustar e redesenhar, com base na auditoria.
1. **Cais e chegada:** Galpão, Armazém, Marçal, Marçal/Raul, Gomes. É a primeira impressão do jogo.
2. **Largo e casas baixas:** Venda, Salão, Padaria, Faria, Moura, Nogueira, B2, Seixas, Amélia.
3. **Encosta e igreja:** Igreja, Oficina da Nina, Batista.
4. **Casas altas e ruína:** Neves, Costa, Ruína.
5. **Leste e ilhota:** Joaquim e as casas sem interior.

## Aceite
- X/Z, o analógico direito e o botão do meio do mouse não giram a câmera em jogo. Conversa (215), revelação (216–218) e interiores (217) seguem iguais no Play Mode.
- O menu de auditoria roda na Ilha_Principal e reproduz os números do diagnóstico, com tolerância de ±2 pontos.
- O GDD tem a decisão e as regras. O Console fica sem erros novos.

## Cuidados
`BuildTerrain174.Build` apaga NPCs e rotinas colocados à mão. Nenhuma região deve ser refeita por ele sem antes salvar as rotinas.
