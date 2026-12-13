# Plano — NPCs e rotinas na ilha v3

**Branch:** `202-npcs-v3` · **Data:** 13/12/2026 · **Spec:** [spec.md](spec.md)

## Resumo e contexto

Integrar as 15 personagens com agendas existentes e Bento à ilha v3, preservando agendas e prefabs. Usar Unity 6000.3.25f1, Built-in, cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`, C# e sistemas existentes. O `NpcWorldRuntimeDriver` usa relógio `CoastalDayNight` e hosts explícitos; cada controlador recebe provedor e registro, e cada walker uma rede. Bento usa `ShopkeeperRoutine` separado. Não atualizar pacotes.

## Dependências e decisões pendentes

1. A branch 202 contém o trabalho da 201, que permanece com validação aberta: revalidar ambas após migrar as NPCs.
2. A decisão posterior da 201 coloca `well_water` e `water_source_square` na cisterna; a 202 ainda menciona chafariz. Seguir a cisterna e corrigir a divergência na spec antes de implementar.
3. Amiga de coral começa no largo e Amigo de verde na praia, aprovado pelo usuário. Não inventar casa nem alterar agendas. A resolução de `home` por NPC e o acesso à casa de Joaquim devem ser verificados no estado integrado.

## Constituição

O desenho mantém o GDD e o elenco, usa Unity e exige evidências rastreáveis. Aparência e caminhos serão avaliados pela câmera de gameplay. Não há exceção constitucional proposta; o aceite depende da 201, das posições pendentes e da validação no Editor e em Play Mode.

## Sequência técnica

1. Revisar a 201 incorporada; examinar relatório de IDs, rede, NavMesh e quatro SmartObjects. Inventariar instâncias, IDs, prefabs, referências, `home` e destinos; conferir caminho completo à ilhota.
2. Instanciar prefabs sob `Ilha v3 — teste/Moradores` nos lotes da spec. Comparar a configuração da instância antiga e recriar diferenças necessárias como overrides de cena, sem alterar prefabs. Usar os dois pontos aprovados.
3. Configurar por instância rede, registro, provedor, animação e agentes. Associar 15 hosts únicos ao driver e relógio existentes, sem driver concorrente. Retirar instâncias antigas. Posicionar Bento e ajustar `counterEnd` ao balcão v3.
4. Verificar destinos, slots e reservas, coleta de água na cisterna, bancos e pesca. Preservar agendas e IDs. Corrigir somente o necessário no escopo.
5. Executar 24 horas de jogo em Play Mode, com amostras horárias, monitoramento contínuo e observação visual. Registrar velocidade do relógio e duração real; não acelerar a ponto de inviabilizar trajetos. Distinguir espera prevista de travamento.
6. Conferir Console, diff de agendas e prefabs e evidências; integrar a entrega à main somente depois da validação.

## Estrutura e verificação

Cena principal e componentes em `Freyja/Assets/_Project/Scripts/NpcScheduling/Unity/` e `Scripts/Prototype/`; documentação e evidências em `specs/202-npcs-v3/`. Executar compilação e checar Console; validar Play Mode, câmera real, atividades e navegação. Aceite: 15 NPCs mais Bento, zero duplicatas na antiga, sem NPC presa mais de 10 segundos enquanto deveria progredir, quedas, atravessamentos ou saída do NavMesh. Ver [pesquisa](research.md), [modelo](data-model.md), [contrato](contracts/validacao.md) e [validação](quickstart.md).

Para a cessão de passagem, reproduzir primeiro o bloqueio de Amélia e Helena nas posições registradas. Verificar no Play Mode que o recuo usa um percurso físico navegável, libera o corredor, mantém colisões e permite retomar os destinos. Incluir no novo ciclo os eventos de cessão e as métricas de progresso, para comparar com as 14 falhas restantes do ciclo anterior.

