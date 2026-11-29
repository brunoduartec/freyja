# Contrato de conteúdo — collect_water

## Fontes canônicas

- Catálogo e receita: `Freyja/Assets/_Project/NpcScheduling/Data/activities.json` e `Data/execution/recipes.json`.
- Rotina demonstradora: JSON individual em `Data/npcs/world_integration/`, salvo e validado pelo Schedule Editor.
- Capacidade e pose da fonte: Smart Object da cena principal.
- Prop/animação: attachment já configurado no NPC e bindings/perfil reais de animação.

## Ordem e ownership

Localizar e reservar a fonte antes de navegar; alinhar/ocupar; equipar; executar animação curta; parar a animação e sair do ponto com segurança; liberar a reserva; navegar à entrega com o mesmo balde; entregar/desequipar; concluir uma ocorrência e reavaliar agenda. O prop permanece owned pela execução depois do release da fonte e é removido no unequip ou cleanup terminal. Nenhum destino de entrega é reservado.

As operações são somente as registradas pelo executor. Cancelamento, janela expirada, falha, timeout, disable e destroy não contam como sucesso e limpam apenas recursos pertencentes à execução.

## Configuração e diagnóstico

O Schedule Editor deve continuar enumerando catálogo e destinos reais. Se o formato atual não carrega uma segunda referência simbólica, acrescentar somente o campo opcional de destino necessário, com backward compatibility e validação explícita. O Debug Monitor identifica operação e destino; durante transporte a fonte já deve estar Available.

## Assets

O GLB Tripo permanece intacto. A fonte derivada e o balde são próprios do projeto e têm `.meta`. Extração só é usada se a malha visual não gerar defeitos; caso contrário, modela-se balde low poly simples. Clip deve ser nomeado, ter caminho/origem registrados e ser observado no Play Mode antes de declarar compatibilidade.
