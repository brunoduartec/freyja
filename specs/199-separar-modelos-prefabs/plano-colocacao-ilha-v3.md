# Plano de colocação dos objetos — ilha nova

## Limite

Atuar exclusivamente nos descendentes de `Ilha v3 — teste`, na cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`. A cena também contém a ilha anterior. Confirmar a hierarquia real antes de cada mudança. Os números de usos do inventário histórico são pistas, não uma lista confirmada de instâncias da v3.

## Estado de partida

- 114 prefabs individuais em `Freyja/Assets/_Project/Art/PropsInventario199/Prefabs/`. Todos possuem malha e textura verificadas pelo Unity; escalas e aparências ainda requerem revisão, incluindo textos gerados.
- A poça `INT-153` está ausente do GLB e não tem prefab.
- A ilha v3 tem `Lotes`, `Cais_Modular_171`, `Praia — objetos de pesca` e `Mina — túnel 183`, além de outras áreas. O inventário `specs/184-inventario-interiores/inventario-interiores.csv` registra usos e medidas históricas.
- O catálogo tem 13 itens classificados como estrutura. Pisos, divisórias, escadas e guarda-corpos podem afetar encaixes e circulação: não serão substituídos em massa.

## Etapas

1. **Mapear a ilha nova.** Identificar as instâncias reais existentes por construção sob a raiz v3, origem, função, medidas, escala, dependências, interações e correspondência com ID/prefab novo. Distinguir substituição equivalente, objeto adicional, item sem local adequado e item já aprovado. Atualizar tabela de acompanhamento com local, quantidade existente, ação e estado. Conferir se versões históricas do inventário correspondem à v3.
2. **Piloto no galpão do cais.** Escolher apenas itens do lote existente que ainda precisem de substituição, começando por objetos comuns como estante, cesto ou barril conforme inspeção. Ajustar escala, pivô, altura, orientação e espaço de uso; preservar caixas e outros assets já aprovados. Validar em câmera de jogo e Play Mode. Mostrar imagens de antes/depois e registrar decisões.
3. **Venda, padaria e oficina.** Após o piloto, substituir por ambiente, começando pelos móveis principais e objetos de maior uso; depois recipientes, ferramentas, alimentos e decoração. Confirmar suporte de cada objeto sobre balcões e prateleiras e preservar acessos e pontos de interação.
4. **Salão/escola e igreja.** Móveis de sala e escola, altar e objetos apropriados a cada lugar; tratar mapas, quadros e textos como revisão de conteúdo antes de usar como pistas.
5. **Casas.** Aplicar primeiro em uma casa representativa, validar camas junto à parede, mesas e cadeiras, armários, cozinha e circulação. Propagar por construção com variação coerente e apenas onde os itens existentes corresponderem. Preservar composições já aprovadas.
6. **Mina, ruína, praia e áreas externas.** Objetos de pesca, iluminação e destroços em locais existentes e apropriados; preservar acessos, iluminação funcional, marcadores e interações. A poça fica pendente até existir um modelo adequado.
7. **Estrutura, em etapa específica.** Levantar medidas e dependências de pisos, paredes, divisórias, escadas e guarda-corpos; testar uma peça e sua navegabilidade antes de qualquer propagação. Se não houver equivalência segura, manter a estrutura atual e registrar impedimento.
8. **Revisão e baixa.** Por ambiente, conferir visual, orientação, colisões, acessibilidade, caminhos, câmera e Console, e fazer uma caminhada em Play Mode. Registrar quantidade real, local e decisão por ID; apresentar capturas e atualizar inventário e evidências. Itens sem local, com geometria ausente ou com problemas continuam pendentes com motivo.

## Critérios

- Nenhuma alteração fora da raiz da ilha v3; não reverter ou substituir conteúdo já aprovado sem motivo comprovado.
- 100% dos itens classificados: instalado e validado, mantido por já estar adequado, sem local aplicável ou pendente com motivo.
- Cada substituição preserva funcionalidade e referências necessárias; não confiar apenas em contagens históricas.
- Escalas e orientação verificadas no contexto; objetos apoiados corretamente, sem interseções visíveis, mantendo passagem e interações.
- Texturas e malhas adequadas; otimizar quando houver necessidade mensurada e preservar qualidade. Não gerar novos modelos nem consumir créditos sem pedido.
- Mostrar capturas por ambiente e atualizar inventário após cada construção; quando a entrega estiver concluída e validada, seguir o fluxo de integração à main exigido pelo projeto.
