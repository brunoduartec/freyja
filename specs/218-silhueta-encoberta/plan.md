# Plano 218

Unity 6000.3.25f1, Built-in Forward. Sem pacotes nem mudança de cena, terreno ou prefab. Base: `main` com a 216 corrigida.

- **Escolha**: as nove amostras da 216 passam a separar casa de obstáculo sólido (relevo, muro de arrimo). Móveis e objetos soltos não contam. Com cinco cobertas, a maioria decide: casa abre a janela, sólido mostra a silhueta.
- **Desenho** (`OccludedSilhouette` e shader próprio): o personagem é desenhado à parte, guardando sua profundidade. Um passe de tela compara com a profundidade da cena e pinta só os pixels encobertos, com contorno escuro por fora. Partes do corpo atrás do próprio corpo não contam.
- **Contorno a tinta da 208**: as normais da câmera não incluem o terreno, por isso as linhas vazam pelo barranco. Nos pixels da silhueta, essas normais são apagadas. O vazamento de outros objetos não muda.
- **Ritmo**: entra com 0,12 s de cobertura, transição de 0,2 s, sai após 0,2 s.
- **Limites**: desligada em interiores revelados, na câmera de ombro e fora da vista elevada.
