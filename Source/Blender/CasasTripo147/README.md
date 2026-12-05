# Exteriores Tripo da spec 147

Os arquivos `.blend` guardam o atlas original empacotado e as peças nas
posições métricas da casa. Os FBX usam a origem da casa, exceto a porta,
que tem origem na dobradiça. `medidas.json` registra os limites do
primeiro cômodo, o encaixe da porta e os nomes dos FBX em
`Freyja/Assets/_Project/Art/Environment/CasasTripo147/Exteriores/`.

Para regenerar uma casa com o Blender 5.2, rode a partir da raiz:

```sh
blender --background --factory-startup --python-exit-code 1 \
  --python Source/Blender/CasasTripo147/recortar_exteriores.py -- A1
```

O mesmo comando sem nomes ao final regenera todas as casas e preserva
os GUIDs existentes. Os recortes interpolam as UVs e as normais do
modelo. As janelas mantêm o vidro pintado no atlas e as esquadrias
foram destacadas como peças próprias. A2 conserva o arco, com um
recorte inclinado nas quinas superiores. B3 e L3 usam as fachadas
adaptadas pela spec 059. Em Unity os lances, guarda e colisores
existentes continuam nos respectivos lotes.

Por casa, nove raios no Blender conferem a passagem pelo vão,
o bloqueio com a folha fechada e a passagem com a folha aberta na
rotação especificada. O teste usa a geometria das paredes e da porta.
