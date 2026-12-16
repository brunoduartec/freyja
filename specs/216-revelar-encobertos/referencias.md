# Referências

- **Baldur's Gate 3.** Recorta construções que cobrem os personagens. O efeito foi [recriado em Godot](https://80.lv/articles/artist-recreates-baldur-s-gate-3-s-occlusion-shader-in-godot) como "occlusion cutout". Em um [tópico da Steam](https://steamcommunity.com/app/1086940/discussions/0/3811785047377002290), jogadores reclamam de buracos desorientadores e de escadas, telhados e pisos que somem. Por isso a proposta limita o recorte à área dos personagens e exige estabilidade.
- **Silhueta atrás de objetos.** A [documentação do Unity](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@12.1/manual/containers/how-to-custom-effect-render-objects.html) mostra a técnica no URP. O Freyja usa Built-in, então serve como referência visual, não como receita.

## Medição de 15/12/2026

Raios paralelos à câmera (35,26°) até 0,5 m e 1,5 m acima do piso, em 1.500 pontos sorteados no NavMesh, descartando os cobertos. Conta como encoberto quando os dois raios batem num colisor. Resultado por rotação: 45° 4,6%, 135° 9,8%, 225° 9,5%, 315° 6,3%. O sorteio é reproduzível (semente 215), mas os moradores presentes podem interferir.

## Pontos para o plano

As 19 construções usam cerca de 79 materiais Standard e 5 de UnityGLTF. Comparar uma solução que não troque esses materiais com uma que os substitua. Na simulação, os vidros iluminados, que ficam fora da hierarquia das casas, permaneceram soltos no ar. O RF-04 cobre esse caso.
