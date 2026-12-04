# Validação do piloto B1

## Referência em Play Mode

A instância `Tripo08` de `Ilha_Principal` usa `Piece08.prefab` e a
textura `Piece08.png`. A posição mundial é (-25,73, 3,54, -24,60), o
giro Y é 345° e a escala uniforme do prefab original é 6,4992003.
A captura de referência foi feita pela câmera do jogo nessa posição,
com a malha original ativa. [B1 original](evidencias/b1-original.png)

## Recorte e montagem

Dos 12.885 pontos distintos da malha original amostrados em células de
1 cm, 12.546 têm um vértice correspondente no piloto a menos de 1 cm
da posição original. A comparação foi feita no Unity, em coordenadas
locais métricas. A porta aberta e os recortes de acesso e dos vidros
respondem pelas mudanças de posição ou remoção esperadas.

Os sete módulos foram importados com escala 1 e usam o material
`Piece08.mat` original. O prefab composto tem sete instâncias
vinculadas e oito colisores. A correção de eixos do FBX fica no filho
visual, com as raízes dos módulos orientadas como a B1 da cena.

No Blender 5.2.2, raios de teste confirmaram o vão da porta bloqueado
com a folha fechada e livre quando aberta a 102°, as aberturas dos
três caixilhos e as superfícies internas do piso e forro.
A fonte tem o atlas empacotado. O Blender foi executado em modo
background porque o bridge interativo estava indisponível.

## Percurso no lote da B1

O piloto foi instanciado temporariamente na mesma pose da B1. A
instância visual antiga e sua caixa de colisão foram desativadas em
Play Mode. O teste usou o controlador e a câmera da cena. A entrada
de movimento foi alimentada no controlador em passos de 1/60 s.

| Marco | X local (m) | Y local (m) | Z local (m) |
| --- | ---: | ---: | ---: |
| Partida | −0,910 | 0,060 | −2,720 |
| Depois de entrar | −0,913 | 0,303 | 0,485 |
| Contato com a parede lateral | 2,240 | 0,303 | 0,485 |
| Retorno ao alinhamento da entrada | −0,910 | 0,303 | 0,485 |
| Saída, com personagem apoiado | −0,910 | 0,082 | −3,462 |

A inspeção independente conferiu GUIDs, referências, hierarquia,
colisores e correspondência do atlas empacotado com `Piece08.png`.
O Console em Play Mode reportou zero erros e nenhuma falha de
compilação.

- [Original antes do recorte](evidencias/b1-original.png)
- [Fachada do piloto, na mesma posição de câmera](evidencias/b1-fachada-piloto.png)
- [Interior pela câmera do protagonista](evidencias/b1-interior.png)

## Reteste da implantação salva

A cena salva referencia `B1_Tripo_Interior` uma única vez no lote B1,
com porta a 102°. Em Play Mode, o controlador do protagonista partiu
do terreno do caminho a Z local −4,40 m. Caminhou até Z +0,653 m e
Y +0,303 m, já sobre o piso interno. Ao retornar pela porta, pisou no
caminho em Z −3,995 m. A instância antiga e a caixa anterior do lote
estavam desativadas durante o teste.
