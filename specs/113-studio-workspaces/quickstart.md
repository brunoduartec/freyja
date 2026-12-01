# Quickstart de validação — 113

## Automatizado

1. `cd Tools/FreyjaStudioProof && npm test`: todos os testes passam, incluindo `workspace-state.test.mjs`.
2. Com o Studio rodando (Docker em 18009 ou `npm start`): `node ui-workspaces.check.mjs http://127.0.0.1:18009/`. O script verifica:
   - SC-001: em cada aba, nenhum bloco de outra área está visível;
   - abas por teclado (←/→, Home/End);
   - `#encaixe`, `#acao` e `#biblioteca` abrem a área certa; recarregar mantém a área; hash inválido cai no padrão;
   - marcador de não salvo na aba Ação depois de adicionar um clip, que continua ao voltar do Encaixe;
   - ao sair da Ação com a sequência em pré-visualização, a prévia volta ao encaixe;
   - zero erros de JavaScript.

## Manual

1. Abrir o Studio e trocar entre as três abas. Confirmar que a barra Mover/Girar/Tamanho/Pivot só aparece no Encaixe e o composer só na Ação.
2. No Encaixe, mover o prop sem salvar e ir para a Ação: a aba Encaixe mostra "não salvo". Montar uma sequência e voltar: as duas edições continuam lá.
3. Na Biblioteca, com modelo, animação e prop prontos:
   - "Encaixar prop nesta combinação" deve abrir o Encaixe com a combinação carregada;
   - "Compor ação com este modelo" deve abrir a Ação com os clips desse modelo.
4. Em largura ≤ 900 px, as abas continuam acessíveis e a prévia continua visível.
5. Com a autoria desconectada, salvar na Ação abre o diálogo de credencial, e depois de conectar a pessoa continua na Ação.

Registrar evidências (capturas e saída do script) em `report.md`.
