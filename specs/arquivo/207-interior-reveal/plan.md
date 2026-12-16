# Plano — POC de revelação de interiores

Branch `207-interior-reveal`. Unity 6000.3.25f1, Built-in. Sem novos pacotes. A constituição exige leitura de personagem e pista na câmera real e evidência por tarefa.

## Montagem e integração

- Cena `Assets/_Project/Scenes/InteriorRevealPOC.unity` isolada da ilha, com prefab existente do jogador, componentes da exploração, rig experimental B, iluminação local e uma casa de dois cômodos. Instanciar móveis B2 e usar volumes simples para estrutura onde facilitam o corte e a montagem.
- Controlador local `Assets/_Project/Scripts/Prototype/InteriorRevealExperiment.cs`. Recebe rig, cinco planos de parede com renderizadores independentes e visuais baixos, telhado, grupos de conteúdo, referência solar e luzes locais. A posição em relação ao piso e a faixas de soleira determina o cômodo. A câmera seleciona faces pelo lado do plano e posição do alvo; a seleção manual permite composição fixa.
- Captura de estados e materiais por instância. Cortes não alteram colisores nem NavMesh. Muretas usam somente malhas visuais. A transparência reutiliza Standard Built-in em modo Fade local. Comparar sombras reais opcionais com o exterior intacto.
- Painel de desenvolvimento pela mesma abordagem IMGUI do painel existente. Zoom e centralização afetam exclusivamente a câmera experimental da cena. A casa inteira e o isolamento de cômodo são combináveis com os três tratamentos.

## Validação

Comparar quinas, limiares, colisão, troca de opções e rota de NPC quando disponível. Testar componente de interação presente e registrar cobertura de Smart Objects e Action Runtime. Fixar luz e enquadramento por conjunto de capturas e inspecionar dia/noite e sombras. Revisão pela banca depois da evidência visual. Integrar à main após validação e preservar as pendências da câmera 206.
