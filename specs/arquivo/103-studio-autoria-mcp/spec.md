# Spec 103 · Autoria visual por agente no Freyja Studio

**Branch** `103-studio-autoria-mcp`
**Data** 29/11/2026
**Estado** Implementada e validada
**Origem** [Roadmap R5](../../../docs/freyja-studio/FREYJA_STUDIO_ROADMAP.md) e prompt 07 do ZIP.

## Histórias e aceite

### P1 · O agente ajusta o prop olhando a prévia

Em um cliente MCP real, o agente busca Ivo, identifica um clip, um prop e uma mão compatível, cria um encaixe de teste e captura o resultado. A demonstração parte de uma pega com um desvio visível. O agente abre a imagem recebida, descreve o desvio, corrige o encaixe e captura novamente sob os mesmos parâmetros para verificar a correção.

**Verificação independente.** Registrar a sequência de chamadas e as duas imagens efetivamente abertas no cliente. A segunda revisão deve conter a correção indicada pela primeira imagem.

### P2 · O autor aprova a revisão e leva ao jogo

O autor abre no Studio o mesmo documento salvo pelo agente, confere a imagem e os valores, faz uma alteração se necessário e exporta a revisão escolhida. No Unity, ele confere o diff e aplica ao destino explícito; a revisão confirmada deve coincidir com a escolhida. O teste usa dados de autoria e uma instância de validação isolados do trabalho corrente.

**Verificação independente.** Abrir um documento de teste já salvo, fazer uma correção pelo Studio, exportar e conferir no Unity o destino, a mão e a transformação aplicada.

## Requisitos

- **FR-001.** Um cliente MCP local autorizado pode buscar o catálogo publicado, inspecionar clips e mãos compatíveis, ler, criar, validar, atualizar e exportar definições. Studio e cliente usam o mesmo serviço de autoria e as mesmas regras de validação.
- **FR-002.** O documento identifica geração, rig, prop, clip de referência, mão e transformação local. Uma atualização exige a revisão de origem. Uma gravação vencida retorna diagnóstico e a revisão atual, preservando o conteúdo já salvo. Duas autorias em IDs distintos podem prosseguir independentemente.
- **FR-003.** O agente pode capturar uma revisão salva ou um rascunho validado usando o mesmo visualizador do Studio. A captura identifica documento, revisão ou rascunho, geração, clip, instante, câmera e resolução. O cliente recebe uma imagem que pode abrir. Geração incompatível, instante inválido, falha de renderização e imagem inacessível produzem diagnóstico explícito.
- **FR-004.** O autor pode revisar e ajustar a definição do agente no Studio e aplicar explicitamente a revisão escolhida pelo importador existente do Unity ao vínculo da atividade. A confirmação identifica o destino e a revisão aplicados.
- **FR-005.** A integração é local, com acesso limitado ao catálogo autorizado, às definições e às capturas do projeto. Entradas fora do escopo e caminhos arbitrários são recusados. O agente pode editar apenas pelo serviço autorizado. O registro da operação indica o resultado e, quando aplicável, documento e revisão.
- **FR-006.** O guia descreve conexão no cliente verificado, comandos disponíveis, um exemplo completo de autoria e os diagnósticos de conexão e captura.

## Critérios de sucesso

- **SC-001.** Em uma execução com um cliente MCP real, o agente cria e corrige um encaixe a partir da inspeção de uma imagem. Duas capturas comparáveis registram o antes e o depois, e a descrição da inspeção identifica o desvio corrigido.
- **SC-002.** O autor abre o documento no Studio e aplica no Unity a revisão selecionada. Documento, revisão, atividade, mão e transformação correspondem à escolha do autor.
- **SC-003.** Duas gravações em documentos distintos são aceitas. Em duas gravações concorrentes baseadas na mesma revisão de um documento, só a primeira é aceita e a segunda recebe o conflito com a revisão atual.
- **SC-004.** Um pedido de captura inválido e um pedido fora do escopo autorizado recebem diagnósticos verificáveis sem alterar as definições salvas.

## Escopo e dependências

- A proposta é demonstrar com Ivo e um encaixe. A coleta com balde é a primeira opção por ter o vínculo já validado no jogo. Confirmar a autorização do clip e dos recursos para inspeção pelo cliente MCP antes da demonstração. Se necessário, usar outra amostra com autorização confirmada e registrar a troca.
- A R3 fornece captura e revisão. A R4 fornece o catálogo com duas atividades e vínculos independentes. A medição T021 da R4 permanece aberta e pode seguir em paralelo, conforme o roadmap. [R3](../100-studio-revisao-visual/report.md) · [R4](../../101-studio-catalogo-pesca/report.md)
- O cliente de referência proposto é o Codex no Mac do projeto. A compatibilidade de conexão e a abertura real da imagem devem ser verificadas cedo. Se não funcionarem, registrar o ponto exato da falha e manter o aceite visual pendente.
- O recorte cobre encaixe local de um prop e revisão humana. Rotinas, missões, geração de assets, edição de animação e hospedagem pública ficam para etapas próprias.
