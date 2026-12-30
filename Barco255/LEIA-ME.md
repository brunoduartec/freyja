# Freyja · Barco 255

Modelo aprovado por Bruno na etapa 1. Abra Barco.blend para editar ou Boat.glb para visualizar. As três vistas PNG mostram o modelo renderizado com a cobertura no lugar e retirada para ver a cabine.

| Arquivo em GLB ou FBX | Estado |
| --- | --- |
| Boat | Saída do hotel |
| Hit | Marca do tiro no motor e rachadura no casco |
| Repair | Motor e casco remendados |

Unidade em metros. No Blender, a proa aponta para −X, a popa para +X e a altura para +Z. O casco mede 6,08 × 2,32 m sem contar motor e defensas. As camas têm 2,06 × 0,55 m. O convés tem dois bancos centrados em X = 1,01 e 1,96 m.

Na cena do Blender, oculte Roof para ver o interior. Para abrir, gire DoorL em −84° e DoorR em +84° no Z local. Hit e Repair são detalhes alternativos ocultos na cena inicial. O material Maré usa Madeira.png, com amostragem pelo pixel mais próximo. Chama é emissivo. A iluminação de estúdio e a câmera estão no arquivo Blender.

Para reproduzir, execute `python model.py` com NumPy, Pillow e Sculta 0.6.0 no PATH. O gerador cria Barco.pipe e as seções OBJ e avalia o modelo em lotes. Em seguida execute `blender -b -t 4 -P studio.py` com Blender 4.3.2. Ambos os comandos recriam os arquivos de saída. Guarde edições manuais em cópias.

A vaga do cais, a corda, as poses e as câmeras serão conferidas no Unity nas etapas de integração.
