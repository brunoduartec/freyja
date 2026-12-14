# Experimentação de câmera isométrica

**Branch**: `206-camera-isometrica`

**Data**: 2026-12-14

**Estado**: aprovada em 2026-12-14

## Cenários e testes

1. **Experimentar (P1)**: durante a exploração, alternar entre a câmera original preservada e uma câmera experimental que acompanha suavemente o personagem ativo, sem girar com ele. Trocar de personagem quando disponível, caminhar, interagir e voltar da conversa; controles e interações devem continuar utilizáveis em ambas as câmeras.
2. **Ajustar (P1)**: em execução, escolher projeção, inclinação, rotação horizontal, zoom, FOV, distância, offset e suavização; aplicar as três configurações iniciais, ajustar livremente e copiar os valores atuais para reprodução. O painel é temporário e restrito ao desenvolvimento.
3. **Comparar (P2)**: observar as alternativas nos mesmos pontos, personagem, iluminação e resolução; registrar capturas, parâmetros, dificuldades e recomendação para o usuário experimentar antes de qualquer decisão definitiva.

### Casos de atenção

- Troca de personagem quando disponível, conversa e retorno à exploração; recuperação após movimento e troca de câmera.
- Passagens estreitas, escadas, fachadas, árvores e entradas: documentar oclusões e obstáculos sem implementar sua correção.
- Mudanças de projeção e zoom devem permitir comparação de enquadramento; o painel não deve bloquear os controles indevidamente.

## Requisitos

- **RF-01**: Preservar a câmera original e permitir alternância em tempo de execução.
- **RF-02**: A câmera experimental deve acompanhar o personagem ativo, com orientação horizontal fixa durante o deslocamento e aproximação/afastamento ajustáveis.
- **RF-03**: Disponibilizar configurações iniciais A (35,26°/45°, ortográfica), B (45°/45°, ortográfica) e C (40°/45°, perspectiva); são hipóteses, não medições de Rue Valley.
- **RF-04**: Permitir testar tamanhos ortográficos 5, 8 e 12 e FOV 15°–30° com distância ajustável; admitir outros valores úteis.
- **RF-05**: O painel deve oferecer projeção, inclinação, rotação horizontal, zoom, FOV, distância, offset e suavização, além da cópia dos valores atuais, sem reinício da cena.
- **RF-06**: Manter movimentação, troca entre personagens quando disponível, interações e diálogo; se necessária, limitar a adaptação dos controles à compatibilidade entre as câmeras. Investigar suporte à troca antes de afirmar que foi validado.
- **RF-07**: Comparar centro da vila, ruas, praia/cais, vegetação, grupos de NPCs e entrada de casa, de dia e à noite quando disponível. Avaliar escala e legibilidade, atividades dos NPCs, profundidade, composição, exploração, mistério, oclusões e aproximação de enquadramento com Rue Valley.
- **RF-08**: Entregar capturas representativas, condições e parâmetros reproduzíveis, recomendação de game design, avaliação independente, problemas para etapas futuras e instruções de uso. Registrar indisponibilidades e falhas observadas sem apresentá-las como testes aprovados.
- **RF-09**: Não reconstruir casas, modificar terreno ou ilha, gerar assets no Tripo, alterar NPCs ou Freyja Studio, implementar interiores ou ocultação de paredes/telhados, nem instalar dependências sem necessidade comprovada.

## Critérios de sucesso

- As três hipóteses e a câmera original podem ser selecionadas em uma mesma execução; todos os parâmetros solicitados podem ser alterados e copiados.
- Os personagens jogáveis disponíveis podem percorrer uma rota com interação e diálogo nas duas câmeras, sem novos erros ou regressões relevantes observados; a troca é verificada se existir.
- As melhores alternativas têm capturas e parâmetros associados, com comparações em condições equivalentes e limitações explicitadas para cada local ou iluminação indisponível.
- A entrega permanece experimental e reversível; a escolha definitiva cabe ao usuário após testar no Unity.

## Premissas

- A direção visual, a cena principal e as dependências existentes são preservadas; o projeto não declara Cinemachine no manifesto ou lock.
- O painel existente deve ser reaproveitado quando adequado. A comparação considera legibilidade de rostos, pistas e interface na câmera real, conforme a constituição e o GDD.
- O suporte atual à troca de personagens ainda requer confirmação; esta entrega não cria um sistema de troca.
- Referência: [Rue Valley](https://ruevalley.com/), descrito oficialmente como RPG narrativo isométrico; os parâmetros técnicos de sua câmera não foram estabelecidos.
