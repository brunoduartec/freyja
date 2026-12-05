# 10.1 — Runtime Integration Audit

## Entrada para /speckit.specify

Comprovar o ciclo Studio → Unity → NPC usando uma ação composta e um perfil de interação existentes. Esta etapa é auditoria com correções incrementais, não reconstrução do runtime. Consulte o roadmap aprovado, as specs 08/09, AGENTS.md e os componentes reais. Se o fluxo já estiver comprovado, documente a evidência e valide somente o que faltar; não crie outra implementação.

## História de usuário

Como autor, quero associar uma ação produzida no Studio a um objeto interativo e vê-la executada no Unity, para confiar no conteúdo produzido pelo navegador.

## Requisitos

- Demonstrar Action Composer + attachment + interaction profile → publicação/importação → resolução por ID → scheduler → reserva → navegação → alinhamento → execução → encerramento e liberação.
- Selecionar uma ação simples existente e uma com prop, se disponíveis. Reaproveitar cenas, NPCs e ferramentas de debug. Não inventar assets ou clips.
- Verificar relógio de mundo versus segundos da animação, fases, cancelamento, timeout de navegação, destino indisponível, limpeza e fallback. Corrigir somente lacunas demonstradas.
- Testar importação idempotente, referências ausentes e versão incompatível, sem publicação parcial. Preservar o mecanismo existente.
- Registrar estado e motivo da falha de forma compacta, evitando logs por frame.

## Aceite

1. NPC desloca-se, reserva/alinha no slot conforme arquitetura vigente, executa clip e prop e encerra sem recursos órfãos.
2. Slot indisponível ou caminho inválido produz fallback ou falha diagnosticável em tempo limitado; NPC não fica travado indefinidamente.
3. Interrupção respeita a política vigente, libera recursos e retoma comportamento permitido.
4. Reimportação não duplica assets/IDs; conteúdo inválido não corrompe dados anteriores.
5. Evidência de execução no Unity (Play Mode ou reprodução manual documentada); compilação e mock não são suficientes. Relate testes não executados.

## Fora de escopo

Novo executor, relógio, GOAP, redesign da API, IK, economia, calendário web, conversão de todo o catálogo.

## Entrega

Mapa do fluxo real, lacunas e correções mínimas, testes e evidências, gate 10.1 e recomendação para 10.2. Reutilize os agentes existentes de implementação e validação em responsabilidades separadas.
