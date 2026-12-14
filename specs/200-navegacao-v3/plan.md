# Plano — navegação da ilha v3

**Branch:** `200-navegacao-v3` · **Spec:** aprovada em 12/12/2026

Adaptar `Freyja/Assets/_Project/Editor/IslandWaypointSetup.cs` para gerar dados e rede próprios na raiz v3, preservando rede e asset antigos. Usar `specs/174-terreno-ilha-v3/layout.json` e instâncias reais, transformando coordenadas locais pela raiz em x=400. Reaproveitar parâmetros do agente e regra de distribuição. Identificar portas e prédios antes de estabelecer pontos.

Gerar `Freyja/Assets/_Project/Data/NavegacaoV3.asset` com colisores elegíveis e limites da v3, sem mar ou triggers. Manter obstáculos e preservar a rede antiga, evitando busca global que a sobrescreva. Usar Unity 6000.3.25f1, MCP e cena principal.

As branches 198 e 199 estão integradas, mas têm tarefas de validação abertas. A 199 não comprovou geração independente e determinística. Trabalhar sobre a cena existente, sem afirmar que essas entregas foram concluídas. O mirante está previsto como isolado embora exista percurso a pé: medir a conectividade real e registrar eventual conflito sem forçar isolamento artificial.

Gerar duas vezes e comparar vértices e triângulos; testar caminhos de cada porta aos destinos pedidos, cais-largo e ilhota/mirante-largo, registrando estados, posições e comprimentos em `evidencias/caminhos.json`. Inspecionar obstáculos e água; verificar compilação, Console e Play Mode. Registrar limitações e preservar `.meta`, GUIDs e cena antiga. Sem novas dependências.
