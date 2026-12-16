# Quickstart de validação

## Pré-requisitos

1. Projeto Unity 6000.3.25f1 aberto pelo MCP na raiz `Freyja/` e cena principal `Assets/_Project/Scenes/Ilha_Principal.unity`.
2. Pacote e clip importados pelo Asset Store/My Assets após autorização da Standard Unity Asset Store EULA; verificar path/rig/loop no Import Settings antes de criar binding.
3. Atividade, receita, slot no cais, mão/prop e rotina de NPC ativo configurados e validados pelo Schedule Editor.

## Execução

1. Abrir `Freyja > NPC > Schedule Editor`, selecionar o NPC ativo da demonstração e conferir origem do JSON.
2. Substituir uma janela adequada por `fish` e o ID de destino do Smart Object de pesca; validar e salvar somente esse JSON.
3. Reiniciar Play Mode para que o provider carregue o JSON canônico.
4. No Debug Monitor, avançar o relógio com tempo de sobra para deslocamento; observar reserva antes de movimento, aproximação, alinhamento, operação de animação e prop.
5. Aguardar término em execução separada; verificar prop removido, slot liberado e atividade posterior efetivamente iniciada.
6. Interromper uma execução separada por cancelamento e por desativação; confirmar limpeza e razão no monitor/snapshot.
7. Executar disputa/falha de navegação, reutilização em outro Avatar compatível e regressões idle/wander/sit; guardar resultados Unity Test Runner e captura Game View no diretório `evidence/`.

## Limites de evidência

Uma captura estática não prova o ciclo. Registrar snapshot JSON do Debug Monitor durante execução e após cleanup, além de capturas em Play Mode do loop e da próxima atividade. Marcar bloqueios de importação ou Play Mode como pendentes, sem simular movimento/pose.
