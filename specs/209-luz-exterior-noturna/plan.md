# Plano — 209 Luz exterior noturna

## Levantamento (RF-001, RF-007) — medido no Editor, `Ilha_Principal`
- Ilha ativa = v3 (x≈360–430). Os 21 fixtures do `VillageNightLights` "Luzes noturnas da vila" são da ilha antiga (x -40..42, a apagar na spec 204). A v3 tem o seu `VillageNightLights` ("Luzes da noite…", 63 fixtures): 9 lampiões de rua + 54 luzes de casa.
- Os lampiões de rua da v3 **acendem** às 22h (range 5,6; nightIntensity 2–2,7; âmbar), mas o raio útil é pequeno e o vão entre vizinhos é 14–29 m (cais↔cais_largo 26 m, cais_largo↔largo_norte 40 m, largo_praia 29 m) → poças isoladas.
- Os "Poste 00/03/07/10/13" do cais (x≈391, z≈-44..-41) são só malha, sem Light. Poste/lampião sem luz: nenhum no túnel (luzes próprias).
- Qualidade ativa: Ultra, `pixelLightCount`=4, sombras All (as luzes de poste não projetam sombra).
- Antes: 87 pontuais na cena, 96 ligadas às 22h (incl. casas/interiores).

## Decisões
- Alcance dos 9 lampiões: 5,6 → 12 m, intensidade 2,1 (queda suave nativa do Built-in até o range).
- 7 postes novos nos vãos (haste + vidro emissivo + 1 luz pontual sem sombra), ligados ao `VillageNightLights` existente (mesmo ciclo dia/noite). Cor âmbar; 1 rosa suave (largo) e 1 ciano suave (praia leste) como destaque.
- Sem Tripo, sem alterar casas/terreno. Ferramenta idempotente: menu `Freyja/Luz 209/Aplicar luzes externas` (`Assets/_Project/Editor/ExteriorNightLights209/`).
- Custo: +7 luzes pontuais (87→94 na cena), todas com `shadows=None`; com `pixelLightCount`=4 o Unity rebaixa as menos importantes a vértice. Alcance 12 m atinge mais objetos; aceitável porque são poucas fontes e só à noite.

## Não coberto (ficam como follow-up)
Fogueira na praia e janelas extras (perguntas 1–2 da spec): não feitas; só o emissivo/luz já existentes nas casas.
