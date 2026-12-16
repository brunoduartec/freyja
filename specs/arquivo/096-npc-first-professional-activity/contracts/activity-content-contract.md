# Contrato de conteúdo: atividade profissional

## Fontes canônicas

- Catálogo: `Freyja/Assets/_Project/NpcScheduling/Data/activities.json`.
- Receita: `Freyja/Assets/_Project/NpcScheduling/Data/execution/recipes.json`.
- Rotina NPC: JSON individual referenciado pelo provider da cena em `Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration/`.
- Capacidade física: Smart Object/slot serializado na cena principal.
- Binding e attachment: configuração do NPC/animation profile e um Transform real na mão.

Não introduzir um catálogo secundário, configuração de rotina paralela, novo monitor ou scheduler.

## Ordem e ownership

Receita usa apenas operações carregadas pelo `ActivityRecipeLoader`. Segue o contrato 087: localizar candidatos compatíveis, reservar antes de navegar, mover, alinhar e ocupar o mesmo handle, executar a pose/loop, limpar a ferramenta, sair com segurança e liberar o handle próprio. Operações de animação mantêm identidade e propriedade do Animator descritas no contrato 091. Falha e cancelamento nunca são sucesso; preservar razão no evento/snapshot existente.

## Animação e ferramenta

O semantic ID aponta para um clip examinado após importação. Clip de espera é cíclico, sem root motion relevante e válido para Avatar humanoide suportado pelo perfil. A ferramenta usa um prefab low poly dentro de `Assets/_Project/`; sua origem e referências de licença são registradas. O prop só existe no mundo enquanto equipado e parentado à mão configurada, com offsets locais editáveis.

## Autoria e diagnóstico

Schedule Editor enumera o `fish` dinamicamente e escreve somente o JSON individual selecionado, em Edit Mode. A agenda salva só passa a valer pelo ciclo normal de carregamento da cena. O Debug Monitor é a evidência de runtime; preview/editor isolados não provam execução física.
