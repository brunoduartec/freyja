# Modelo de integração — 202

- **NPC com agenda:** ID único, prefab, posição inicial, agente, walker e controlador; 15 instâncias. Controlador recebe provedor e registro válidos; walker usa rede v3.
- **Bento:** uma instância com `ShopkeeperRoutine` e extremidade do balcão ajustada; não é host de agenda.
- **Mundo:** um driver ativo, relógio e 15 hosts distintos; registro ligado à rede v3 e pontos ativos para IDs de agenda. A resolução de `home` e a conectividade serão verificadas após a 201.
- **Atividade:** agenda existente, destino, SmartObject e slots; reservas devem ser liberadas ao concluir ou cancelar.
- **Amostra:** tempo de jogo, tempo real, ID, posição, atividade e destino esperado; Bento identificado como rotina independente. Eventos contínuos registram falta de progresso, saída do NavMesh, queda ou colisão.

Sem migração de dados ou alterações de JSONs e prefabs.

