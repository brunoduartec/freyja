# Modelo de dados · Freyja Studio R3

## Documento de encaixe salvo

A definição R2 continua em `Tools/FreyjaStudioProof/data/attachment.json` com `schemaVersion: 1`. Identifica a revisão, o personagem, a geração exportada, o clip de referência, o prefab, a mão semântica e seu caminho no rig. Posição, quaternion e escala permanecem locais à mão. Os identificadores Unity continuam como strings. O serviço atribui uma revisão a cada gravação aceita.

## Rascunho e histórico

A sessão guarda o último documento salvo com seu ETag, a cópia de trabalho com a última transformação válida e uma revisão externa pendente quando houver conflito. Valores parciais do formulário ficam separados do encaixe válido e bloqueiam salvar ou capturar até serem corrigidos. O histórico guarda estados de mão e TRS no início e no fim de cada edição, inclusive reset. A escolha de um clip para observar muda o player. Aceitar esse clip como referência do documento ocorre no salvamento explícito.

- **Limpo → editado** quando o autor muda a mão, os valores ou o clip que será salvo.
- **Limpo → limpo** ao adotar automaticamente uma revisão externa. O histórico reinicia na nova base.
- **Editado → conflito** ao encontrar uma nova revisão ou receber rejeição de escrita condicional. O rascunho e o histórico continuam disponíveis.
- **Conflito → limpo** ao aceitar a revisão externa. **Conflito → editado** ao confirmar a revisão externa como base da próxima tentativa e manter o rascunho. Uma resposta mais recente invalida essa confirmação.
- **Qualquer estado → desconectado** ao perder o serviço. Na reconexão, verificar a revisão antes de liberar a gravação. Um salvamento bem-sucedido atualiza a base. O player e a câmera vivem na sessão.

## Confirmação da aplicação

Uma observação do Editor associa o identificador do componente na cena ao vínculo `collect_water`, à revisão registrada e ao resultado da verificação do estado atual. Aplicar, desfazer, refazer ou alterar diretamente o componente pode mudar a observação. A interface mostra o rótulo de aplicação somente quando a confirmação está atual, o destino é o verificado e a revisão observada coincide com a revisão salva. O rascunho é exibido separadamente.

## Captura

O pedido aponta para revisão salva ou snapshot explícito do rascunho e contém geração, clip, instante em segundos, preset de câmera e dimensões. O resultado contém PNG e JSON com origem, pose e parâmetros efetivos da câmera. A identidade do rascunho deriva do conteúdo validado e normalizado. A pose é amostrada no intervalo fechado do clip, independente do estado de reprodução da bancada. A captura tem validade local para a geração que forneceu os GLBs.
