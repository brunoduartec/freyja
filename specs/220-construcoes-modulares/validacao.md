# Validação — spec 220

Unity 6000.3.25f1, Ilha_Principal, checkout isolado. Os quatro prefabs ativos cabem nos lotes existentes. As duas instâncias Tripo e os blocos da oficina e do galinheiro ficaram inativos. A montagem reutiliza peças do kit, incluindo paredes, águas do telhado, cumeeiras e mobiliário. As duas luzes externas dos modelos antigos foram desativadas. As casas e a oficina têm luzes internas próprias.

| Lote | Área ocupada no lote (m) | Resultado em Play Mode | Câmera elevada |
|---|---:|---|---|
| Amélia Faria | 6,39 × 6,38 | Entrada, térreo, subida, desembarque no piso a 2,60 m, descida e saída. Corte 0 → 1 → 0, alternando dois pisos. | [Fachada](captures/amelia-fachada.jpg) · [Térreo](captures/amelia-terreo.jpg) · [Superior](captures/amelia-superior.jpg) |
| Joaquim Neves | 4,44 × 4,18 | Entrada até a mesa de sementes e retorno ao patamar. Corte 0 → 1 → 0. | [Fachada](captures/joaquim-fachada.jpg) · [Interior](captures/joaquim-interior.jpg) |
| Oficina da Nina | 4,18 × 5,44 | Subida pela escadaria da igreja, saída lateral até a porta da oficina, bancada e saída. Corte 0 → 1 → 0. | [Fachada](captures/oficina-fachada.jpg) · [Interior](captures/oficina-interior.jpg) |
| Galinheiro dos Seixas | 3,28 × 3,39 | Percurso a partir da lateral da rampa dos Seixas, pelo quintal até a frente da porta de serviço. | [Vista do quintal](captures/galinheiro.jpg) |

O teste usou o CharacterController do protagonista, com deslocamentos sucessivos sujeitos aos colisores e início posicionado nas proximidades de cada percurso. Conferiu o piso selecionado, os renderizadores ocultos durante o corte e a restauração na saída. A NavMesh retornou caminho completo da venda ao ponto de rotina externo da oficina e do patamar da ilhota ao ponto da casa do Joaquim. O teste de rotinas se limitou a esses dois trajetos.

A compilação final passou. O Unity registrou zero erros ativos no Console após a rodada. As capturas foram feitas com a câmera jogável, com giro para mostrar os acessos da oficina e do galinheiro. O ângulo inicial esconde a entrada da oficina atrás da construção ou do relevo. A escadaria da igreja continua sendo o acesso confirmado.
