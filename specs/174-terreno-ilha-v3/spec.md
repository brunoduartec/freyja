# Especificação: terreno da ilha a partir da planta v3

**Branch:** `174-terreno-ilha-v3` (158 estava ocupado no Mac por 158-piloto-substituir-casa; a sessão na nuvem publica em `claude/project-thread-g1wdi7`)
**Data:** 2026-12-08
**Estado:** aprovada por Bruno em 2026-12-08
**Pedido:** experimentar um terreno novo com o gerador do teste 020, seguindo a planta v3 da ilha.

## Contexto

O teste 020 (`Tools/Terrain020/BuildTerrain020.cs`) gerou por código um trecho de 48 × 56 m: heightmap com patamares exatos para dois lotes, caminho com meio-fio, pedras de costa, cais e blocos no lugar das casas. As peças vêm de `Source/Blender/Terrain020/build_kit.py`.

A planta v3 (`/mnt/project-files/design/mapa-novo/planta-ilha-v3.png`, decisões de 08/12/2026) define a ilha inteira: 12 casas mais a casa de Joaquim, venda, padaria, oficina, salão com escola, igreja, galpão do cais, horta, cisterna, galinheiro, ruína, mirante, ilhota, matas leste e oeste e praia. O terreno mantém o tamanho atual (cerca de 110 × 110 m), com a vila mais densa.

## Cenários e avaliação

### 1. Caminhar pela ilha nova (P1)

O responsável percorre com o protagonista de 1,80 m: cais → largo → igreja → borda norte → horta → ruína → mirante, e cais → praia → padaria → largo.

**Aceitação:** o percurso todo é feito a pé, sem saltos, sem ficar preso e sem atravessar o chão. Uma vista geral de cima e uma gravação na câmera do jogo permitem comparar com a planta.

### 2. Conferir a implantação (P1)

Cada construção da planta tem um patamar plano no tamanho do lote, com a frente voltada para o caminho e um bloco provisório (volume + telhado + porta, como no 020).

**Aceitação:** os 21 lotes de `layout.json` existem nas posições da planta, com desvio de até 0,5 m na posição e 0,10 m na planicidade. Nenhum bloco invade caminho.

### 3. Ler as zonas (P2)

Praia, matas, horta, largo e ilhota são reconhecíveis na vista de cima e na câmera do jogo, por textura (areia, grama, calçamento, terra) e por volumes provisórios (cilindros/cones para as matas).

### Casos de borda

- A crista norte termina hoje no limite do terreno: o gerador precisa descer até o mar antes da ilhota, deixando o mirante na beira.
- A ilhota fica separada por mar (cerca de 25 m), visível do mirante, sem caminho por cima d'água; mina e travessia na maré baixa ficam só marcadas.
- Patamares vizinhos de casas densas (2 a 4 m entre elas) não podem criar degraus que prendam o personagem; desníveis maiores usam muro de contenção do kit.

## Requisitos

- **RF-001:** Novo gerador `Freyja/Assets/_Project/Editor/Terrain174/BuildTerrain174.cs` (menu Freyja/Terreno 174), baseado no 020, que lê `specs/174-terreno-ilha-v3/layout.json` como única fonte de lotes, caminhos, matas e pontos. Mudar a planta deve exigir só editar o JSON e rodar de novo.
- **RF-002:** Relevo base vindo das alturas atuais (`alturas-atuais-5m.json`, amostradas a cada 5 m), suavizado, com uma montanha ao norte (pedido de 08/12/2026: o mirante fica na encosta), patamares para os lotes, o largo e a horta, caminhos com rampa contínua (escadaria com rampa de colisão acima de 20°) e borda descendo ao mar. Ilhota como segundo terreno pequeno.
- **RF-003:** Reaproveitar o kit 020 (pedras, muro, meio-fio, píer). Peças novas só se faltarem, no mesmo `build_kit.py` ou em um kit 174.
- **RF-004:** Montar tudo num objeto raiz "Ilha v3 — teste", deslocado da ilha atual (origem em x = 400) na cena `Ilha_Principal`, que pode ser ligado e desligado. A ilha atual não muda.
- **RF-005:** Marcar sem conteúdo final: pontos da lagarta (1 a 11), segredos A a D, entrada da mina, binóculo do mirante.
- **RF-006:** Entregar vista geral, três vistas próximas (cais, largo, borda norte) e vídeo do percurso, mais um parecer: adotar, ajustar ou refazer.

## Critérios de sucesso

- **CS-001:** 21 de 21 lotes com patamar e bloco nas posições da planta.
- **CS-002:** Os dois percursos do cenário 1 completos sem bloqueio.
- **CS-003:** Do largo ao cais em até cerca de 1 minuto a pé (meta do GDD).
- **CS-004:** Rodar o gerador duas vezes dá o mesmo resultado; mudar um lote no JSON muda só aquele lote.

## Fora do escopo

Casas finais, interiores, kit modular de casas (spec 127), vegetação final, mar novo, NPCs e rotinas, mina jogável e travessia na maré baixa.

## Execução

O Unity e o Blender rodam no Mac do Bruno. A implementação e as evidências serão feitas lá, depois da aprovação desta spec.

## Parecer da rodada 4 (08/12)

**Adotar como base, com ajustes pontuais.**

- Implantação: 21 lotes com patamar e bloco nas posições da planta; nenhum caminho a menos de 1 m de lote; largo plano; nenhum trecho acima de 35° (CS-001 ok).
- Caminhar: os dois percursos do cenário 1 e as duas trilhas completos com o controle de verdade, sem travar nem escorregar (CS-002 ok).
- Tempo: cais → largo em 21 s pela rua do cais e 32 s pela praia, bem dentro da meta de ~1 min (CS-003 ok).
- CS-004 (determinismo): o gerador só lê `layout.json` e sementes fixas, mas a comparação formal de duas gerações não foi feita nesta rodada.
- Ajustar depois: terraço sul da horta junto ao muro, cota e acabamento das escadarias (hoje degraus só visuais sobre o terreno), substituir volumes provisórios (barcos, túnel, travessia, árvores) e definir a câmera no modo exploração na ilha nova (o rig do cais ficou em modo conversa no teste).
- Próximo passo sugerido: trocar a ilha atual pela v3 na cena e começar a colocar as casas do kit modular nos lotes.

## Parecer da rodada 5 (08/12)

**Adotar.** Horta e largo planos (desvios 0,00 e 0,08 m), escadarias com degraus no terreno e meio-fio do kit 020, câmera de exploração do jogo seguindo o jogador na ilha v3 (objeto de teste liga/desliga; ilha atual inalterada). Teste com a sessão e a câmera reais: cais → largo → igreja → ruína → mirante sem travar, cais → largo em 20 s. Pendências para depois da integração: decidir se `rota_fundos` e `igreja_ruina` continuam paralelas perto da ruína, borda da Faria (Teresa) e troca dos volumes provisórios (outra spec).

## Registro final (integração, 08/12)

- Entregue: gerador `BuildTerrain174.cs` (menu Freyja/Terreno 174) lendo `layout.json`; ilha v3 ao lado da atual na `Ilha_Principal`, com relevo, montanha ao norte, 21 lotes com blocos provisórios, largo e horta planos, 41 muros de arrimo, escadarias com meio-fio do kit 020, matas, trilhas, segredos e marcadores.
- Jogável em teste: menu "Começar o jogo na ilha v3" liga `IlhaV3Visita` (desligado na cena); a ilha atual segue igual.
- Evidências: `evidencias/` (relatório do gerador, teste andando, vídeos de órbita e percurso, vistas na câmera do jogo).
- Critérios: CS-001, CS-002 e CS-003 atendidos; CS-004 sem comparação formal de duas gerações.
- Pendências (outras specs): trocar volumes provisórios (casas, barcos, túnel, travessia, árvores), mirante com desvio de 1,06 m nos cantos do retângulo (o patamar é redondo), trocar a ilha atual pela v3 quando a vila estiver montada.
