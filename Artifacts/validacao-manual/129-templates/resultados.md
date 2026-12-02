# Resultados · 129-templates

Execução: 2026-12-01T21:28:46.668Z

- **1** Usar template Pescar com vara (Execução, Clip e prop): **PASSOU**
  - botão habilitado: true; status: "Template adicionado: clip e prop. O encaixe fica somente leitura nesta ação; edite no template."; link: {"hidden":false,"href":"/?template=Pescar_com_vara.tooluse"}; nota: "Encaixe vindo de template: somente leitura. Editar no Template"; campos do encaixe: actionProp:desab | actionAnchor:desab | fitPositionX:desab | fitPositionY:desab | fitPositionZ:desab | fitScale:desab | fitRotationX:desab | fitRotationY:desab | fitRotationZ:desab | fitRotationW:desab | attachSegment:ativo | attachTime:ativo | detachSegment:ativo | detachTime:ativo; segmentos: "Fishing01_Loop4.000 s · segmento 1 · de template: Pescar com varaEntradaExecuçãoSaídaSubirDescerRemoverVelocidadeInício do trecho (s)Fim do trecho (s)"
  - Imagens: `01a-template-escolhido.png`, `01b-template-na-acao.png`, `01c-bloco-template.png`, `01d-encaixe-somente-leitura.png`
- **2** Editar no Template abre a aba Template com o template: **PASSOU**
  - href: /?template=Pescar_com_vara.tooluse · URL após clique: http://127.0.0.1:18009/?template=Pescar_com_vara.tooluse · template aparece na tela: true
  - Imagens: `02-aba-template-aberta.png`
- **3a** Pescar com vara na fase Entrada é recusado: **PASSOU**
  - mensagem: "Animação em loop só é aceita na fase Execução: ela toca uma vez por iteração." · avisos: ""
  - Imagens: `03a-entrada-recusada.png`
- **3b** Pegar balde com vara já na ação é recusado com oferta Usar só o clip: **PASSOU**
  - mensagem: "A ação já tem outro prop. Até a 119 cada ação aceita um prop: use só o clip deste template." · avisos: "" · oferta visível: true
  - Imagens: `03b-balde-recusado.png`

  - Após "Usar só o clip": status "Template adicionado: clip. O encaixe fica somente leitura nesta ação; edite no template.", avisos ""
- **4** Só o prop: prop definido sem segmento novo; Attach/Detach: **PASSOU**
  - Observação: o prop fica definido (WaterBucket no seletor), sem segmento novo; Attach/Detach ficam vazios porque exigem um segmento (tempos locais ao segmento). Estado do prop mostra Nenhum sem segmento. [detalhe] estado do prop: "Nenhum" · segmentos: "" · opções Attach+Detach: 0
  - Imagens: `04a-so-o-prop.png`, `04b-attach-detach.png`

## Nova parte · 2026-12-01T21:29:31.182Z

- **5a** Template mudou: aviso Atualizar/Manter ao reabrir a ação: **PASSOU**
  - id da ação de teste: 58ee9e3d-fb93-4bf5-9973-abfac2a25de9; salvar: "Salvo · revisão 0e1e2c222d2c."; PUT template: 200; aviso: "ZZ teste validacao mudou desde que foi usado nesta ação. AtualizarManter"; botões: Atualizar / Manter
  - Imagens: `05a-aviso-template-mudou.png`
- **5b** Clique em Atualizar aplica o template novo: **PASSOU**
  - status: "Template atualizado nesta ação. Salve para gravar a mudança."; aviso após: ""
  - Imagens: `05b-depois-atualizar.png`
- **5c** Clique em Manter mantém a cópia da ação: **PASSOU**
  - status: "Mantido: a cópia segue como está nesta ação."; aviso após: ""
  - Imagens: `05c-depois-manter.png`
- **6a** Abrir a ação real pela biblioteca carrega a prévia sem mais cliques: **PASSOU**
  - duração total: 4.133 s; Reproduzir habilitado: true
  - Imagens: `06a-previa-carregada.png`
- **6b** Reproduzir avança prévia e timeline juntas (início, meio, fim): **PASSOU**
  - rótulo do tempo ~1,9 s: 5.080 s; depois: 8.133 s; sequenceCurrent: Saída · segmento 3 · concluída
  - Imagens: `06b-reproduzindo-inicio.png`, `06c-reproduzindo-meio.png`, `06d-reproduzindo-fim.png`
- **6c** Pausar: **PASSOU**
  - rótulo após clique: Pausar
- **6d** Clique na régua no meio posiciona a prévia: **PASSOU**
  - tempo: 2.006 s; cursor: 24.6627%
  - Imagens: `06e-regua-meio.png`
- **6e** Parar volta ao início: **PASSOU**
  - tempo após Parar: 0.000 s; rótulo: Reproduzir
- **6f** Repetir ligado: após uma volta a reprodução continua: **PASSOU**
  - tempo após ~6 s: 7.179 s; rótulo: Pausar
  - Imagens: `06f-repetir-ligado.png`
- **6g** Atalhos: espaço alterna, Home vai ao início, End vai ao fim: **PASSOU**
  - espaço → "Pausar"; End → 8.133 s; Home → 0.000 s
- **7a** MCP add_template_to_action mode clip na fase execute: **PASSOU**
  - resposta: {"status":200,"etag":"\"220dc197450f352750edcdd74a176e6f1d9a8b157a989ee156458c98eaf7c2da\"","schemaVersion":5,"id":"58ee9e3d-fb93-4bf5-9973-abfac2a25de9","name":"ZZ acao 129-5 77630","catalogGenerationId":"5ff25ade84c942
- **7b** MCP add_template_to_action com Pescar com vara na fase enter é recusado: **PASSOU**
  - resposta: {"status":422,"etag":null,"error":"Animação em loop só é aceita na fase Execução: ela toca uma vez por iteração.","field":"template","code":"invalid_reference"}
