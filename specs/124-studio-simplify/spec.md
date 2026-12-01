# Feature Specification: Studio simplificado — Templates e Ação, com configurações num menu

**Feature Branch**: `124-studio-simplify`

**Created**: 2026-12-01

**Status**: Draft — revisada com o usuário em 2026-12-01; aguardando aprovação

**Input**: Ao clicar em "Studio completo", a tela de templates "some" (não há caminho de volta). O usuário pediu para simplificar: só as telas **Template** e **Ação**; a Biblioteca vira **configurações**, escondidas num menu aberto por um botão no topo.

## Situação atual (observada)

- Duas páginas sem ligação de volta: Templates em `/` e Studio completo em `/avancado` (abas Biblioteca, Encaixe do prop, Ação). `index.html` não tem nenhum link para `/`.
- **Biblioteca:** 5 seletores de pasta que, desde a 120, **não têm efeito** (o Unity usa pastas fixas); seletor de modelo (só existe o Ivo); caixas de marcar e "Preparar selecionados", embora a preparação já seja automática; atalhos para Encaixe e Ação.
- **Encaixe do prop:** faz o mesmo que Templates, mas preso ao Ivo da cena, aplicando em `world_ivo`, com muitas opções técnicas.
- **Ação:** sequência de até 3 clips sem loop, já filtrada para o Ivo.

## Proposta

1. **Duas telas no topo: Template · Ação.** A mesma barra aparece nas duas páginas (`/` e `/avancado`), com a tela ativa marcada. Trocar de tela recarrega a página (são dois arquivos).
2. **Botão de configurações (⚙) no topo, à direita, nas duas telas.** Ele abre um painel lateral por cima da tela, que fecha no ✕, no Esc ou clicando fora, com:
   - **Pastas:** as três pastas fixas (animações, props, modelo Ivo), só para consulta, com contagem;
   - **Itens:** estado de cada animação e prop (pronto, pendente ou falhou, com o motivo) e o botão **Preparar pendentes no Unity**, que só aparece quando há pendentes;
   - **Conexão:** a situação do serviço e do Unity e o "Conectar" da chave de autoria (hoje no cabeçalho do Studio completo; a Ação precisa dela para salvar);
   - **Avançado:** link "Encaixe no Ivo da cena" para `/avancado#encaixe`, a tela antiga que aplica direto na cena e é usada pelo teste `ui-save-apply`.
3. **Saem da interface:** a aba Biblioteca, a aba Encaixe do prop (continua acessível pelo link em Avançado), os 5 seletores de pasta, o seletor de modelo, as caixas de marcar e os atalhos.
4. **Ação** continua como está; só a barra e o cabeçalho mudam.
5. **Servidor e Unity** não mudam: as rotas atuais atendem o painel.

## User Scenarios & Testing

### User Story 1 — Duas telas, ida e volta (P1)

1. **Given** Template ou Ação, **When** o autor clica na outra na barra, **Then** chega a ela e consegue voltar do mesmo jeito.

### User Story 2 — Configurações fora do caminho (P1)

1. **Given** qualquer tela, **When** o autor clica em ⚙, **Then** o painel abre com pastas, itens, conexão e avançado, e fecha no ✕, no Esc ou clicando fora, sem perder o trabalho da tela.
2. **Given** itens pendentes ou com falha, **When** clica em **Preparar pendentes no Unity**, **Then** o Unity prepara e a lista e as telas atualizam.

## Requirements

- **FR-001**: Barra Template · Ação comum às duas páginas, com a tela ativa indicada.
- **FR-002**: Painel de configurações compartilhado (um só arquivo JS/CSS usado pelas duas páginas) com as quatro seções acima, acessível por teclado (botão com rótulo, foco preso no painel aberto, Esc fecha).
- **FR-003**: Abas Biblioteca e Encaixe removidas da barra; `/avancado#encaixe` continua funcionando; `/avancado` sem hash abre a Ação.
- **FR-004**: Testes de navegador:
  - `ui-workspaces` reescrito para a barra e o painel;
  - `ui-other-model` retirado (outros modelos deixaram de existir);
  - `ui-library-shortcut` trocado por uma verificação do painel e da navegação;
  - `ui-save-apply` e `ui-sequence-playback` continuam passando.

## Success Criteria

- **SC-001**: Template ↔ Ação em um clique, nos dois sentidos.
- **SC-002**: Nenhum controle sem efeito na interface; as configurações só aparecem ao abrir o painel.
- **SC-003**: `node --test` e os testes de navegador mantidos passam.

## Assumptions

- Fora do escopo: juntar tudo numa página só (sem recarregar), mudar a lógica da aba Ação, remover código de servidor ou Unity e apagar a tela de Encaixe.
