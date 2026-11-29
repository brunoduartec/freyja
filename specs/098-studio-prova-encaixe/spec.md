# Freyja Studio R1 · Prova do encaixe no rig de Ivo

**Branch** `098-studio-prova-encaixe`  
**Data** 28/11/2026  
**Estado** Em avaliação  
**Origem** Roadmap revisado, revisão arquitetural e prompt original 01 do ZIP Freyja Studio.

**Objetivo.** Descobrir se o autor pode confiar que um ajuste feito no balde durante a animação de Ivo no navegador reaparece na mesma posição e orientação ao voltar ao Unity.

## Cenários de uso e teste

### P1 · Comparar o encaixe de referência

O autor abre um visualizador simples com Ivo, o balde na mão direita e dois clips existentes de fornecedores distintos. Pode reproduzir, pausar e selecionar um instante. O balde acompanha a mão durante o movimento e ao saltar entre instantes.

**Aceite.** Para cada clip, o avaliador compara o encaixe com uma referência obtida em uma instância de teste no Unity antes da exportação. A comparação cobre início, meio, último frame antes da repetição ou fim, pico de alcance e um instante entre amostras. As imagens emparelham instante e câmera e incluem a pega em detalhe e a perspectiva de jogo.

### P1 · Ajustar e voltar ao Unity

O autor desloca e gira o balde em relação à mão durante a reprodução e pode ajustar a escala quando a pega visual exigir calibração. Guarda o ajuste localmente, fecha a página, reabre e volta a vê-lo. Em seguida, aplica a configuração à instância de teste no Unity.

**Aceite.** Ao reabrir, o autor vê os mesmos valores e referências. O avaliador repete a comparação nas mesmas amostras, com o ajuste ativo nos dois ambientes. A cena principal e os assets originais conservam seus valores. Um osso ausente, um rig incompatível ou um ajuste inválido gera diagnóstico e impede a aplicação parcial.

### P2 · Interpretar a evidência

O avaliador recebe um relatório por clip e instante, com valores de referência, desvios, pior caso, capturas e procedimento para repetir a prova. O cliente de agente tenta abrir uma captura autorizada do mesmo visualizador usando o acesso a artefatos já disponível.

**Aceite.** O relatório indica se a prova de fidelidade passou, ficou parcial ou falhou, e recomenda a próxima decisão. Registra separadamente se o agente conseguiu abrir e inspecionar a imagem e o motivo de eventual falha.

### Casos de borda

- Clip, prefab, subasset ou osso inexistente ou ambíguo. Identificar a referência quebrada para correção.
- Escala inválida, valor não finito, duração incompatível ou pose no limite de repetição. Rejeitar o ajuste inválido e registrar o instante efetivamente comparado.
- Exportação direta incompatível com o Avatar. Experimentar poses já avaliadas no rig e submetê-las ao mesmo aceite. Se o erro persistir, registrar o bloqueio.
- Fornecedor, licença ou asset indisponível. Completar as amostras autorizadas, registrar cobertura parcial e levar qualquer substituição ou redução de escopo à avaliação.

## Requisitos funcionais

- **RF-01 — Amostra rastreável.** Registrar origem e permissão de uso de cada amostra, versão do projeto e do exportador, rig, instância, pivô do prop e configuração efetiva de reprodução. Usar uma instância descartável do mesmo Avatar de Ivo como referência.
- **RF-02 — Visualização e ajuste.** Alternar entre os dois clips, reproduzir, pausar e buscar um instante no visualizador. Ajustar posição, rotação local e, após o feedback do usuário de que o balde estava pequeno, escala na mão direita durante a reprodução. Guardar e reabrir a configuração de teste.
- **RF-03 — Identidade e retorno.** Preservar GUID e identificador local de 64 bits sem arredondamento ou perda de sinal, e identificar a mão por rig e mapeamento verificado. Aplicar a configuração salva exclusivamente à instância de teste após validar todas as referências e os valores.
- **RF-04 — Comparação reproduzível.** Documentar convenções de eixos, unidades, orientação, hierarquia, escala, pivô, frequência de amostragem, loop e deslocamento da raiz. Registrar os efeitos observados de restrições de animação. Medir a mão, o prop relativo à mão e pontos da alça em espaço do personagem, considerando rotações equivalentes.
- **RF-05 — Evidência e decisão.** Guardar capturas, medições por amostra e a recomendação de avanço. Registrar o resultado da inspeção de imagem pelo agente. Capturas destinadas ao agente usam material expressamente autorizado para esse uso.

### Entidades

- **Amostra** — Ivo, Avatar, mão direita, clip identificado e prefab do balde.
- **Encaixe de teste** — Prop e osso de referência, posição, orientação e escala relativas à mão.
- **Medição** — Clip, instante, câmera, versão do encaixe, referência original e desvios de posição, orientação e escala.

## Critérios de sucesso

- **CS-01** — Dois clips de fornecedores distintos, um por fornecedor, apresentam os cinco tipos de amostra descritos acima e evidência antes e depois do ajuste.
- **CS-02** — Em cada amostra, a divergência física na mão e em dois pontos distintos da alça fica em até **5 mm**, a divergência angular da mão e do prop em até **1°**, e o erro relativo de escala em até **1%** por eixo. Conferir a adequação desses limites à alça e à câmera antes da rodada de aceite e registrar qualquer revisão justificada para avaliação.
- **CS-03** — O autor completa um ciclo de ajuste, reabertura e aplicação ao Unity com IDs preservados e sem alteração da cena principal. Uma referência incompatível deixa a instância de teste íntegra.
- **CS-04** — Outro avaliador consegue repetir o procedimento usando o relatório. O resultado da prova e o resultado de acesso à imagem pelo agente ficam explícitos. Uma falha de pose, identidade ou cobertura impede declarar aprovação plena.

## Premissas e escopo

- O balde e o binding de coleta foram observados na árvore local da 097. A base versionada usada nesta spec contém a 096. Confirmar a disponibilidade do balde e do binding na base de execução antes da prova. A vara da 096 é uma alternativa a submeter à avaliação se o balde estiver indisponível.
- Os candidatos são `Armature|PickUp_Table` da biblioteca Quaternius/itch.io e `HumanF@Fishing01 - Loop` de Kevin Iglesias/Asset Store. Confirmar se “Low Poly Game” designa a biblioteca Quaternius e verificar permissões por asset e destino antes de exportar. O teste de imagem do agente pode usar uma amostra própria ou outra de uso confirmado.
- Um personagem, um prop, uma mão e dois clips. A entrega é um visualizador de teste e um relatório. Backend, catálogo geral, MCP dedicado, integração com receitas de produção, edição de animação e migração de rotinas pertencem a entregas posteriores.
