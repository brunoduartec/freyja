# Plano — pontos de rotina na ilha v3

Estado: execução autorizada. Bruno confirmou `front_L4` na casa Moura e água na cisterna em 13/12/2026.

- Usar Unity 6000.3.25f1, a cena principal e a rede/NavMesh da v3 integrada na spec 200; manter intactas as agendas JSON.
- Mapear os identificadores conforme o campo e seu uso real: ponto, região ou objeto de atividade. O registry faz busca exata e agrupa por região; não implementa aliases automaticamente.
- Criar pontos e configurar objetos de atividade na v3 com os destinos confirmados. Verificar referências, reservas, posições na NavMesh e carregamento das agendas.
- Validar no Editor, inclusive Play Mode e Console, registrando resultados por identificador. Distância de até 0,5 m da NavMesh não demonstra que uma rota é completa.
- A spec 200 está integrada com aceites pendentes: rotas da casa de Joaquim na ilhota são parciais, mirante conectado, tempo cais–largo acima da meta e erros/avisos de Console registrados. Não declarar essas limitações resolvidas sem evidência.
- `home` é consultado como região e o método atual agrupa várias casas; não presumir que o runtime já escolhe a casa individual de cada NPC. Verificar o fluxo e registrar a limitação.

Constituição: preservar IDs, cena principal, arquivos `.meta` e decisões aprovadas; execução e validação no Editor, com evidência por tarefa. Nenhuma alteração de pacotes ou agendas está prevista.
