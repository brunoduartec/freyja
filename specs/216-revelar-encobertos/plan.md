# Plano 216

Unity 6000.3.25f1, Built-in Forward, sem pacotes nem mudança de cena ou prefab. Base: `main` com a 217.

- **Detecção** (`OccluderWindow`, criada pelo `CaisCameraRig`): nove amostras do corpo, em três alturas e na largura dos ombros. Usa colisores e, onde não existem (telhados), a caixa orientada de cada peça visível. Abre com cinco cobertas por 0,12 s, mantém com uma e espera 0,2 s para fechar. Um morro na frente do corpo impede a abertura. Acompanha o jogador e, em conversa, o morador.
- **Construção**: grupo do lote que contém o colisor atingido, mais vidros soltos dentro do volume. Relevo, muros e vegetação não abrem a janela.
- **Recorte** (`OccluderWindow.shader`): mesmos cálculos de luz do Standard, com descarte de pixels dentro da elipse. Só enquanto a janela está aberta, a casa recebe cópias dos materiais. Ao fechar, os originais voltam. Sombras não são recortadas.
- **Contorno a tinta**: o efeito da 208 lê `_CameraDepthNormalsTexture`, que ignora shaders próprios. Um CommandBuffer redesenha ali só a casa aberta, com o mesmo recorte.
- **Mistério**: a casa inteira, com móveis, sai do recorte. Moradores dentro dela recebem o mesmo recorte.
- **Convivência**: desligada dentro de interiores revelados (212, 217) e na câmera de ombro.

Alternativas descartadas: segunda câmera com a casa oculta (dobra efeitos e custo) e troca definitiva de materiais (altera assets).
