# Spec proposta AC-6 — Vários props e transferência entre encaixes

**Criada:** 01/12/2026 · **Estado:** rascunho de backlog, não aprovado · **Origem:** parte adiada de 08.3 · **Depende de:** 109 e AC-1; só entra com caso real que precise dela.

## Problema

A 109 limita a ação a uma instância de prop e rejeita a segunda. O prompt 08.3 pedia vários props por atividade, identidade lógica por instância e transferência entre sockets do mesmo prop (ex.: balde da mão direita para a esquerda).

## Histórias

### H1 — Mais de um prop na mesma ação (P1)

O autor adiciona duas ou mais instâncias (ex.: balde e corda, ou o mesmo prefab duas vezes), cada uma com ID lógico próprio, perfil de encaixe reutilizado e seus eventos.

**Aceitação:**
1. Instâncias do mesmo prefab são distinguidas pelo ID lógico, não pelo prefab.
2. Preview e Unity mostram presença correta de cada instância em qualquer instante; repetir playback não acumula objetos.
3. Ownership e reserva: cada instância pertence à execução do NPC; cancelamento limpa todas.

### H2 — Transferir entre encaixes (P2)

Evento `transfer` move uma instância entre dois encaixes compatíveis do mesmo personagem, se preview e runtime suportarem de forma consistente; senão é rejeitado.

**Aceitação:**
1. Transferência inválida (osso incompatível, instância não anexada) é recusada pela API.
2. Seek antes/depois da transferência reconstrói o encaixe correto.

## Regras

- Editar um perfil de encaixe compartilhado mostra o impacto nas ações que o usam antes de salvar.
- Sem física de props, inventário ou transferência para objetos do mundo.

## Critérios de sucesso

- **SC-1**: ação com dois props executada em Play Mode e Player sem resíduos em conclusão, cancelamento e falha.
- **SC-2**: teste de seek com ≥ 2 props e eventos coincidentes produz estado idêntico por reprodução e por busca.
