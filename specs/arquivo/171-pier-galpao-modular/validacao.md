# Validação do cais modular

[Cena principal](../../../Freyja/Assets/_Project/Scenes/Ilha_Principal.unity) ·
[Prefab](../../../Freyja/Assets/_Project/Prefabs/Cais_Modular_171.prefab) ·
[Fonte Blender](../../../Source/Blender/CaisModular171/CaisModular.blend)

## Montagem

32 módulos em FBX, 18 materiais e 261 instâncias, montados no Editor por
`Tools/CaisModular171/Assemble.cs`. Galpão em terra, no lugar do anterior.

Antes: [geral](evidencias/atual-geral.png) · [topo](evidencias/atual-topo.png).
Depois: [geral](evidencias/unity-geral.png) · [topo](evidencias/unity-topo.png) ·
[chegada](evidencias/unity-chegada.png) · [registro](evidencias/unity-registro.png).
Câmera do jogo: [braço](evidencias/jogo-chegada.png) ·
[porta](evidencias/jogo-interior.png).

## Play Mode

Ensaio com chamadas sucessivas ao controlador do jogador, sem teclado.

- Início no braço → porta → mesa → vila → ponta do braço: concluído.
- Passagens oeste e leste do galpão: concluídas.
- Braço, ponta, bordas, três paredes, parede da janela e porta fechada:
  bloquearam. Junto aos barris o personagem sobe parte deles.
- Navegação da vila ao ponto de pesca: caminho completo.
- Nenhuma recuperação de queda.

## Console e cena

Compilação sem erros; avisos antigos do pacote `org.khronos.unitygltf`.
A cena salva tem o cais modular ativo e as peças antigas desativadas.
`Freyja → Piloto Cais → Restaurar cais anterior` desfaz (a ida e volta foi
executada ao remontar).

## Limitações

- Da mesa, a porta dá para o braço e o mar, sem a vila da ilustração
  (decisão: manter a porta voltada para a ponte).
- O galpão não tem forro.
- Porta e caderno não têm interação no jogo.
- Moradores não foram observados andando no cais novo.
- A máscara de mar calmo sob o píer continua com o formato antigo.
- Noite, iluminação interna e tela de título não reavaliadas.
