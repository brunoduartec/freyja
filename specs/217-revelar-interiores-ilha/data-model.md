# Configuração dos cortes

Cada instância configurada na cena referencia seus pavimentos. Cada pavimento tem uma cota, um volume para enquadrar a planta, volumes de ocupação opcionais, módulos visuais de 20 cm e renderizadores a ocultar. Os volumes adicionais da igreja seguem o formato da planta. O volume dos Gomes acompanha a escada externa e a varanda. Os renderizadores preservam a capacidade de lançar sombra, quando disponível. Os apoios de objetos montados aparecem junto do corte.

A câmera usa o alvo atualmente seguido e centraliza a planta respeitando a margem em ambos os eixos do quadro. Os vizinhos configurados só somem enquanto um dos raios de visibilidade do piso atravessa seu volume visual. A física original permanece ativa. Os estados visuais são capturados ao abrir e recuperados ao fechar.
