# Validação da casa modular

## Blender

Os oito FBX reimportaram com escala e eixos esperados e com UV0 ativa. Paredes,
caixilho e piso formam volumes fechados. Raycasts em ambos os sentidos
atravessaram a entrada e atingiram a verga, a parede interna, a janela, o piso
e o forro, com as normais esperadas. Foi usado o MCP Blender em modo CLI, pois
o bridge interativo estava indisponível.

## Prefabs no Unity 6000.3.25f1

Nove prefabs importados e salvos. A casa montada tem 18 instâncias vinculadas,
26 renderizadores, cinco materiais com texturas de 32 × 32 e 14 colisores de
malha. Os painéis lisos se repetem nos fundos e nas laterais. A fachada
mantém os caixilhos escuros e os detalhes laterais do modelo de referência.

## Play Mode em Ilha_Principal

O prefab foi instanciado temporariamente, com um estrado de teste, usando o
`CaisPlayerController`, o `CharacterController` e a câmera real da cena.
O ensaio alimentou diretamente a entrada de movimento do controlador em
passos de 1/60 s. Posições locais em metros, com a entrada em Z = 3,50:

| Marco | X | Y | Z |
| --- | ---: | ---: | ---: |
| Partida | 0,00 | 0,03 | 4,80 |
| Após entrar | 0,00 | 0,04 | 0,70 |
| Encostado na parede direita | 2,46 | 0,04 | 0,70 |
| Após recentralizar | −0,09 | 0,04 | 0,70 |
| Após sair, ainda apoiado | −0,09 | 0,04 | 5,55 |

O resultado confirma entrada, circulação, bloqueio pela parede lateral e
saída. O console reportou zero erros na sessão Play Mode e compilação sem
falha. Houve um aviso de acesso à API da conta. O histórico anterior registrava
erros de metadados do pacote UnityGLTF.

Capturas pela câmera do jogo em 960 × 540:

- [Fachada](evidencias/fachada.png)
- [Interior](evidencias/interior.png)
