# Resultados · 117-timeline

Execução: 2026-12-01T21:38:17.247Z

- **11a** Arrastar clip dentro da fase reposiciona o clip: **NÃO EXECUTÁVEL** (a fase de Execução estava sem espaço livre: os dois clips ocupam toda a faixa, então não há para onde arrastar; falta um gap para testar)
  - antes: PickUp_Table ·@0%/9.76562% ; FishingThrow01@9.76562%/15.2344% ; PickUp_Table ·@25%/9.76562% ; FishingThrow01@84.7656%/15.2344% · depois: PickUp_Table ·@0%/9.76562% ; FishingThrow01@9.76562%/15.2344% ; PickUp_Table ·@25%/9.76562% ; FishingThrow01@84.7656%/15.2344% · status: Prévia pronta. O indicador usa tempo absoluto e identifica o segmento ativo. | Selecione um clip ou um marcador para ver os valores exatos. | Ação aberta. Edite a ordem ou a lista e salve para criar uma nova revisão.
  - Imagens: `11a-antes-arrastar-clip.png`, `11b-depois-arrastar-clip.png`
- **11b** Arrastar clip para fora da própria fase é recusado: **PASSOU**
  - antes: PickUp_Table ·@0%/9.76562% ; FishingThrow01@9.76562%/15.2344% ; PickUp_Table ·@25%/9.76562% ; FishingThrow01@84.7656%/15.2344% · depois: PickUp_Table ·@0%/9.76562% ; FishingThrow01@9.76562%/15.2344% ; PickUp_Table ·@25%/9.76562% ; FishingThrow01@84.7656%/15.2344% · status: Prévia pronta. O indicador usa tempo absoluto e identifica o segmento ativo. | Selecione um clip ou um marcador para ver os valores exatos. | Mover o segmento quebraria a ordem das fases: enter, execute, exit.
  - Imagens: `11c-arrastar-fora-da-fase.png`
- **11c** Attach: arrastar dentro do clip move; fora do clip é recusado: **PASSOU**
  - left após arrastar para dentro: 14.9219%; left após arrastar para fora da faixa do clip: 14.9219%; status: Prévia pronta. O indicador usa tempo absoluto e identifica o segmento ativo. | Attach · FishingThrow01 · tempo local  s · tempo global 1.273 s. | Recusado: o marcador fica dentro do clip do próprio evento. Solte sobre o bloco do clip.
  - Imagens: `11d-marcador-attach-dentro.png`, `11e-marcador-attach-fora.png`
- **11d** Marcadores: valores exatos no inspetor (campo numérico): **PASSOU**
  - campos: number=0.007; texto do inspetor: "Attach · FishingThrow01 · tempo local  s · tempo global 0.840 s."
  - Imagens: `11f-inspetor-marcador.png`
- **12** Teclado: Tab foca clip e setas reordenam: **PASSOU**
  - foco com Tab: timeline-clip · FishingThrow01 · 1.300; antes: PickUp_Table ·@0% ; FishingThrow01@9.76562% ; PickUp_Table ·@25% ; FishingThrow01@84.7656%; após →: PickUp_Table ·@0% ; PickUp_Table ·@9.76562% ; FishingThrow01@19.5312% ; FishingThrow01@84.7656%; status: Prévia pronta. O indicador usa tempo absoluto e identifica o segmento ativo. | FishingThrow01 movido para a posição 2 de 4.
  - Imagens: `12a-setas-direita.png`, `12b-setas-esquerda.png`
- **13** Parar durante a reprodução: playhead ao início, prévia pausa, rascunho continua: **PASSOU**
  - tempo ao reproduzir: 2.014 s; após Parar: 0.000 s; playhead: 0%; rótulo: Reproduzir; status do rascunho: Prévia pronta. O indicador usa tempo absoluto e identifica o segmento ativo. | Parado no início. O rascunho foi mantido.
  - Imagens: `13a-reproduzindo-antes-parar.png`, `13b-depois-parar.png`
- **14a** Visual 1280x800 com a ação real/teste aberta: **PASSOU**
  - timeline: 848x312 px; ver comparação com docs/freyja-studio/action-timeline-mockup.png na conclusão
  - Imagens: `14a-1280x800.png`
- **14b** Visual 1600x1000 com a ação real/teste aberta: **PASSOU**
  - timeline: 1168x312 px; ver comparação com docs/freyja-studio/action-timeline-mockup.png na conclusão
  - Imagens: `14b-1600x1000.png`
