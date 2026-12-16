# Pesquisa — 202

**Runtime.** Reutilizar driver, controladores, registro e rede existentes. O driver serializa relógio e hosts; o controlador, provedor e registro; o walker, rede. Um runtime paralelo duplicaria a execução.

**Dependência e água.** Usar os pontos e SmartObjects da 201 concluída, com coleta na cisterna conforme decisão posterior registrada na cópia atual da 201. A spec 202 aprovada usa cisterna. A integração e o teste da 201 não estão comprovados.

**Instâncias e Bento.** Configurar referências como overrides de cena, comparando com as instâncias antigas, sem alterar prefabs. Bento mantém sua rotina independente; seu `counterEnd` serializado precisa ser conferido no novo balcão.

**Evidência temporal.** Combinar amostras por hora, monitoramento contínuo e inspeção visual: amostras isoladas não provam ausência de travamento ou atravessamento. Os 10 segundos são tempo real durante deslocamento esperado, excluindo espera intencional. A velocidade do relógio deve permitir que trajetos ocorram.

**Pendências.** O usuário aprovou Amiga de coral no largo e Amigo de verde na praia. A conectividade da ilhota e a resolução de `home` por NPC exigem verificação após integração da 201.



## Inventário e diagnóstico no Editor (13/12/2026)

- Projeto `/Users/bruno.duartec/Documents/Projects/Freyja/Freyja`, cena `Ilha_Principal`, 15 controladores no driver e relógio `CoastalDayNight`; registry e provider próprios da v3 na rede v3. A sessão MCP pode alternar entre dois editores: validações posteriores usaram `--project-path` explícito.
- Onze moradores já eram instâncias de prefabs, com overrides e referências de cena. Os quatro de Elenco045 e Bento não têm prefab de personagem correspondente: são objetos da cena com modelos FBX. Foram preservadas e movidas as instâncias existentes, inclusive as conectadas a prefabs, para conservar IDs, overrides e referências; isto diverge da instrução de recriá-las a partir de prefabs.
- O ponto de Joaquim na ilhota é amostrado na NavMesh; o caminho ao largo é parcial e termina em (401,94; 2,95; 90,54). O bake 200 exclui a faixa submersa; não foi comprovada uma correção segura da travessia.
- A aproximação de água anterior ficava em componente isolado da NavMesh. Após mover approach e pose para o exterior, ambos os caminhos a partir da Batista ficaram completos. No Play Mode, Ivo encontrou, reservou e ocupou o slot, executou a animação e concluiu a entrega em `world_ivo_home`; a seleção de `home` usa o destino configurado individualmente. A confirmação visual e o ciclo de 24 h continuam pendentes.
- Pontos da venda também estavam em componente isolado. O destino (392,94; 7,04; 4,86) foi testado com caminho completo a partir de Faria (Amélia).

- A travessia visual de maré baixa contém 28 peças `Banco de areia` sem Collider; ficam ao nível da água (centro y=-0,06, altura 0,12). Não constituem uma superfície física coletada pelo bake existente. Uma ligação de navegação sem corrigir e validar a superfície física permitiria atravessar água; não foi adicionada.
- Com relógio ajustado temporariamente às 11h06, Helena e Luana reservaram slots, chegaram e executaram atividade nos bancos. Captura da câmera de gameplay em `evidencias/bancos-game.png` e eventos em `bancos-playmode.json`. Personagem do jogador foi posicionada temporariamente para enquadramento.
- Console no fim da sessão: erros de metadados UnityGLTF preexistentes e duas mensagens `CalculatePolygonPath: invalid input` causadas por teste exploratório que passou destino não amostrado; não indicam compilação quebrada. A recompilação direcionada não reportou falhas.
