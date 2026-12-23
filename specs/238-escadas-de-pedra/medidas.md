# 238 · Medidas e cuidados para a execução

Lido em 23/12 da `main` em `3745b652`, sem o Editor. O terreno é o `EncostaMina_Terreno.asset`, usado pela cena. Os lances vêm de `specs/174-terreno-ilha-v3/layout.json`. **Confira na cena antes de gerar**, porque ela tem ajustes feitos à mão.

## Lances

Coordenadas de mundo (x, y, z), do pé ao topo. Tudo fica em `Ilha v3 — teste/Escadarias/Escadaria <nome>`. “Fora da reta” é quanto o terreno sobe (+) ou desce (−) em relação à rampa ideal, no eixo.

| Lance | Pé | Topo | Comp. | Desnível | Incl. | Espelhos | Fora da reta (m) | Pico local |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `rota_fundos 6` (piloto) | 411,0 · 19,3 · 36,5 | 412,5 · 22,6 · 42,5 | 6,2 m | 3,25 m | 28° | 18 | +0,02 / −0,15 | 29° |
| `rota_fundos 1` | 384,5 · 13,9 · 25,0 | 384,5 · 18,2 · 32,0 | 7,0 m | 4,33 m | 32° | 25 | **+0,81** / −0,01 | **57°** |
| `rota_fundos 3` | 398,5 · 17,0 · 32,5 | 399,5 · 19,1 · 36,0 | 3,6 m | 2,14 m | 30° | 12 | +0,04 / −0,18 | 40° |
| `igreja_ruina 0` | 405,5 · 11,2 · 16,0 | 405,5 · 14,4 · 24,0 | 8,0 m | 3,16 m | 22° | 18 | +0,01 / −0,16 | 30° |
| `largo_norte 1` | 394,9 · 7,4 · 5,8 | 393,9 · 8,6 · 7,4 | 2,0 m | 1,17 m | 30° | 7 | 0 / −0,14 | 36° |
| `largo_norte 2` | 393,9 · 8,6 · 7,4 | 389,0 · 10,8 · 8,5 | 5,0 m | 2,19 m | 24° | 12 | +0,04 / −0,12 | 35° |
| `largo_norte 6` | 378,0 · 13,4 · 19,5 | 375,5 · 15,3 · 23,5 | 4,7 m | 1,90 m | 22° | 11 | 0 / **−0,90** | **49°** |
| `trilha_oeste 3` | 356,0 · 11,0 · 6,0 | 359,0 · 14,9 · 15,9 | 10,3 m | 3,91 m | 21° | 22 | +0,03 / 0 | 21° |
| `trilha_leste 0` | 429,8 · 14,4 · 38,4 | 414,5 · 24,0 · 45,5 | 16,9 m | 9,61 m | 30° | 55 | 0 / −0,15 | 31° |
| `largo_igreja 1` | 405,5 · 6,9 · 5,0 | 405,5 · 11,2 · 16,0 | 11,0 m | 4,32 m | 21° | 25 | **+0,47** / −0,22 | **48°** |

- Total: 205 espelhos de ~17,6 cm. `rota_fundos 8` já foi trocado pela escada do mirante e está desligado.
- **Hipótese para o desvio dos moradores:** a malha aceita até 46° (`IslandWaypointSetup.cs`). Três dos quatro lances que eles evitam passam disso num trecho de 0,4 a 1 m, onde o terreno tem um calombo. A rampa de 21° a 32° deve resolver. `largo_norte 1` também é evitado e não passa do limite: a causa é outra.
- **Encontros:** `largo_igreja 1` e `igreja_ruina 0` seguem na mesma reta e se tocam em z = 16, em frente à Igreja. `largo_norte 1` e `2` se tocam com 45° de curva. Curvas fechadas, de 70° a 90°: as duas pontas de `rota_fundos 1` e de `rota_fundos 3`, o pé de `rota_fundos 6` e o topo de `trilha_oeste 3`. O pé de `largo_igreja 1` vira 49°. O topo do piloto encontra a escada do mirante (cota 22,74) com ~32° de curva.

## Onde mexer

| Item | Cena | Gerador (para não voltar) |
| --- | --- | --- |
| Terreno | `Terreno v3 (heightmap)`, `Draw Instanced` | `BuildTerrain174.cs:456`. Atualizar também o comentário de `IslandWater.shader:243` |
| Torre | `Lotes/Igreja — torre do sino`, centro em (393,1 · 30,0), com colisor | `BuildTerrain174.cs:488` |
| Rede | `Praia — objetos de pesca/Rede` em (409 · 1,54 · −38,5) e três `Estaca` em x 407, 409 e 411, z −36,9 | `BuildTerrain174.Praia191.cs:60-64` |
| Degraus e meio-fio | `Escadarias/…` | `BuildTerrain174.cs:514-560` |
| Muros | `Muros de arrimo` (48 peças `Wall_2m` na geração) | `BuildTerrain174.cs:564-585` |

Seguir o caminho do mirante: gerador Sculta → GLB → `exportar_*.py` → FBX → menus `Freyja/Escadas`, que podem rodar de novo sem duplicar.

- `mirante.py` já tem `bloco`, `perfil`, `escada()` e a rampa em `colisao()`. Ele gera tudo ao ser importado: separe as funções comuns ou proteja a última linha com `if __name__ == "__main__"`. `escada()` precisa receber comprimento, desnível, largura e semente.
- O núcleo sob os degraus deve descer além do vão do terreno. Em `largo_norte 6` são 90 cm.
- Reusar o material `Mirante_Pedra`. O varal entra em `Source/Blender/Rede230/build.py`, com `Rede_Malha`, `Rede_Corda` e `Rede_Cortica`.

## Cuidados

1. **Rampa de colisão já deu problema.** Uma versão anterior usou caixas retas, que formavam quina nas curvas fechadas (igreja → ruína) e prendiam o personagem (`BuildTerrain174.cs:560-561`). A do mirante passou em Play Mode: a ponta continua até 45 cm abaixo do último degrau e entra no terreno. Usar esse perfil, apoiar os patamares no mesmo nível e testar primeiro as curvas.
2. **Não rodar `BuildTerrain174.Build`.** Ele apaga NPCs e rotinas colocados à mão.
3. **Terreno só sob a pedra.** Baixar apenas onde ele fura a rampa, dentro da largura com muretas, com cópia do asset antes. Em 22/12 um rebaixo maior transformou a escada do mirante em vala.
4. **Escadas fora de `Lotes`.** O que está em `Lotes` vira não caminhável na malha. Depois de cada etapa que mexa em colisor, rodar `Freyja/Navegação/Refazer só a malha`.
5. **Muros dentro do grupo `Muros de arrimo`, com colisor na layer 8.** `OccluderWindow` acha os muros por esse nome para mostrar a silhueta.
6. **Grama.** Cerca de 590 tufos do `GramaV3Layout` ficam onde entram as muretas. Remover só esses, sem mudar o número de células, e reassentar os que perderem o chão.
7. **Degrau solto de Ivo.** A ponta direita do primeiro degrau de `largo_igreja 1` virou `Degrau solto` (7° e 6°), com pedras e caixa de reparos ao lado. Preservar o ponto `vida_degrau` e deixar a peça solta também na escada nova.
8. **Cenas.** `CinematicTake.Ground` escolhe o colisor mais próximo da altura do roteiro, até 1,2 m. Com terreno e rampa juntos, o ator pode pisar no de baixo. A E01 está ancorada no pé da escada, em (406,6 · 7,0 · 4,7).
9. **`Freyja/Portas visíveis/Ligar escadas aos caminhos`** ignora lances com menos de dois renderers. Manter degraus e muretas em malhas separadas.
10. **Torre.** O colisor sai junto com o cubo. Atrás dele há um barranco que sobe 4 m em 4 m. Conferir se Nilo não fica preso ali.
