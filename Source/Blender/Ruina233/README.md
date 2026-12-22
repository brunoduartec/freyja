# Ruína · kit modular 233

Original preservado em `TripoAi/chafariz/ruinas/ruinas.glb` com 77.408 triângulos. As 12 partes conservam as UVs. O canto 03 recebeu um recorte em L e as duas faces internas usam tijolos do próprio atlas. A fonte editável e o GLB com esse recorte têm 76.598 triângulos e três texturas 2K incorporadas.

Os FBXs em `Freyja/Assets/_Project/Art/Environment/Ruina233/` somam 34.400 triângulos, com redução só nas plantas. Escala unitária. O material Standard usa cor e normal compartilhadas, com acabamento fosco. O mapa de rugosidade e metal permanece na fonte.

Pisos de 2 m. O pivô fica no nível inferior. Usar colisão plana no nível dos ladrilhos, cerca de 8,5 cm acima da base em escala 1. A hera 25 pendura pelo alto e a trepadeira 26 encosta pelo verso. Os módulos não têm colisores automáticos.

O CSV de teste em `output/Dungeon233/` usa a transformação local de Construção — Ruina_179. A montagem definitiva ainda precisa de ajustes no corte das paredes, colisões, encaixes e passagem da mina.

| Peça | Fonte | FBX | Dimensões no Unity em metros (X × Y × Z) |
|---|---:|---:|---|
| 01_Muro_Reto | 954 | 954 | 2.4 × 1.32 × 0.46 |
| 02_Muro_Rompido | 2344 | 2344 | 2.4 × 1.65 × 0.46 |
| 03_Canto | 2622 | 2622 | 1.667 × 1.545 × 1.624 |
| 04_Base | 772 | 772 | 2.4 × 0.44 × 0.46 |
| 21_Piso_Trincado | 798 | 798 | 2.0 × 0.095 × 2.0 |
| 22_Piso_Quebrado | 1714 | 1714 | 2.0 × 0.1 × 2.0 |
| 23_Piso_Raizes | 3686 | 3686 | 2.0 × 0.257 × 2.0 |
| 24_Piso_Mato | 5594 | 5594 | 2.0 × 0.282 × 2.0 |
| 25_Hera | 9668 | 3480 | 1.653 × 1.209 × 0.33 |
| 26_Trepadeira | 12254 | 3920 | 1.949 × 2.035 × 0.404 |
| 27_Samambaia | 19294 | 4630 | 1.152 × 0.797 × 0.745 |
| 28_Capim | 16898 | 3886 | 1.404 × 0.599 × 0.9 |
