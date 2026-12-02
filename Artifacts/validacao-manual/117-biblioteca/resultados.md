# Resultados · 117-biblioteca

Execução: 2026-12-01T21:32:17.087Z


Criadas 20 ações de teste pela API (página tem 20 itens; 12 não bastavam para paginar) (prefixo "ZZ lib 117 37101"); status: 22 ações no total na biblioteca.
- **8a** Lista pagina: primeira página e Carregar mais: **PASSOU**
  - itens na primeira página: 20; Carregar mais visível: true; status: "20 ação(ões) exibida(s); há mais."
  - Imagens: `08a-lista-primeira-pagina.png`
- **8b** Carregar mais acrescenta itens sem duplicar: **PASSOU**
  - itens após Carregar mais: 22 (antes 20); status: "22 ação(ões) exibida(s)."
  - Imagens: `08b-depois-carregar-mais.png`
- **8c** Busca por nome filtra a lista: **PASSOU**
  - itens com busca "…07": 1
  - Imagens: `08c-busca-por-nome.png`
- **8d** Abrir carrega a ação no editor: **PASSOU**
  - nome no editor: "ZZ lib 117 37101 03"
  - Imagens: `08d-abrir.png`
- **8e** Duplicar cria cópia e abre a cópia: **PASSOU**
  - nome aberto: "ZZ lib 117 37101 03 (cópia)"; cópias na lista: 1
  - Imagens: `08e-duplicar-e-abrir-copia.png`
- **9a** Excluir cópia pela UI pede confirmação e remove da lista: **PASSOU**
  - diálogo: "Excluir ação /       Excluir “ZZ lib 117 37101 03 (cópia)”? Ações publicadas como atividade ou importadas no Unity não podem ser excluídas. /        /         Cancelar /         Excluir ação"; itens antes 20, depois 20; cópia ainda na lista: false
  - Imagens: `09a-confirmacao-excluir.png`, `09b-lista-depois-excluir.png`
- **9b** Excluir a ação real é recusado e nada é apagado: **PASSOU**
  - diálogo abriu: true; mensagem: "Ação publicada como atividade: a receita ainda a referencia. Não é possível excluir."; API ainda retorna a real: 200; erro de página: 0
  - Imagens: `09c-recusa-excluir-real.png`
- **10a** Diálogo de rascunho aparece ao abrir outra ação (Continuar = ficar): **PASSOU**
  - texto: "Alterações da ação não salvas /       Esta ação tem alterações não salvas. Escolha como continuar antes de abrir outra. /        /         Continuar editando /         Descartar e trocar /         Salvar e trocar"; nome após Continuar: "RASCUNHO NAO SALVO"
  - Imagens: `10-dialogo-stay.png`
- **10b** Descartar abre a outra ação e perde a alteração: **PASSOU**
  - nome após Descartar: "ZZ lib 117 37101 05"
  - Imagens: `10-dialogo-discard.png`
- **10c** Salvar grava a alteração e depois abre a outra: **PASSOU**
  - nome na API após Salvar: "RASCUNHO NAO SALVO"; nome aberto (outra ação): "ZZ lib 117 37101 05"
  - Imagens: `10-dialogo-save.png`
