# Validação dos interiores

Os quatro prefabs de piso, forro, paredes internas e caixilhos são
compartilhados. A1 e B2 foram as primeiras montagens testadas. Depois,
o kit foi aplicado aos nove lotes restantes. Cada fachada conserva
seu atlas Tripo. B3 e L3 reaproveitam as escadas e os apoios da spec 059.

O Blender confirmou o recorte de cada entrada com nove raios de teste.
No Unity 6000.3.25f1, em Play Mode, o controlador do jogo percorreu
entrada, contato lateral e saída nos 11 lotes novos e novamente na B1.
B3 e L4 exigiram mais folga nas vergas internas. B3, L2 e L4 receberam
apoios de soleira. Os percursos começam pelo caminho ou pelo patamar
da escada, conforme o lote. [Resultados por lote](evidencias/percurso.txt).

A auditoria estática verificou os GUIDs e as referências dos prefabs,
uma instância por lote e os vínculos com o kit compartilhado.
A visualização foi feita com a câmera do protagonista.
[Interior A1](evidencias/A1-interior.png) · [Interior B2](evidencias/B2-interior.png) · [Mapa](evidencias/mapa-casas.png).
