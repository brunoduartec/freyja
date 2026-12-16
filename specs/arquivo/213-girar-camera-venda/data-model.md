# Estado da câmera

CaisCameraRig separa o ângulo solicitado, a órbita exibida e a orientação externa guardada durante uma correção automática. A revelação da venda fornece o progresso reversível de 0 a 1. Ao girar manualmente, a orientação externa guardada é descartada. A caminhada mantém o vetor original enquanto a mesma direção permanece pressionada.

BuildingReveal usa grupos de renderizadores com indicação de face local. Telhado e divisória acompanham toda a revelação. Os quatro cantos acompanham as duas faces adjacentes. O prefab guarda a direção local de 45° e os segmentos baixos sem colisores. A instância na ilha referencia os três conjuntos de vidros externos e quatro vizinhos com suas janelas. O estado de sombra e a visibilidade original são restaurados ao terminar a ocultação.
