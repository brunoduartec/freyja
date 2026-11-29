# Modelo de dados de teste · Freyja Studio R1

Documentos só existem no workspace isolado de prova.

## Manifesto de preview

- schemaVersion e generationId identificam formato e geração consistente.
- exporter registra nome e release exata.
- character identifica origem Unity com GUID e file ID como strings, Avatar e impressão do esqueleto.
- clips identificam subasset de origem, binding exportado, duração, loop e root motion.
- bones ligam RightHand e caminho Unity ao nó confirmado do GLB.
- preview informa caminho relativo e hash por arquivo.

Nomes e índices só valem dentro da generationId.

## Encaixe de teste

schemaVersion 1, id, revision, generationId, character, clip, prop, bone, localPosition XYZ, localRotation quaternion XYZW e localScale XYZ. GUID/file ID são texto decimal assinado. Posição e escala são finitas. Escala é positiva. Quaternion é não nulo, normalizado e finito. Transformação é local ao osso e raiz original do prefab.

## Medição

Cada registro contém revisão, generationId, clip, segundos, estado do loop, câmera, transforms Unity e browser da raiz, mão, raiz do prop e dois pontos da alça. Inclui escala dos ancestrais, distância, erro angular, escala relativa, pior caso e captura pareada.
