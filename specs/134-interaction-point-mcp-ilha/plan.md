# Implementation Plan: Interaction Point Editor 09C

**Branch**: `134-interaction-point-mcp-ilha` | **Spec**: [spec.md](spec.md)

## Summary

Estender o `mcp-server.mjs` com as operações de perfil sobre a API da 132/133, usar a preparação de cena compartilhada para capturas identificadas, validar dois fluxos reais (humano e agente) pelo mesmo pipeline de aplicação e execução, montar o catálogo real de perfis da ilha e documentar.

## Technical Context

**Language/Version**: Node.js 22 (MCP e API), C# Unity (regressão/evidência).

**Testing**: `mcp-profiles.smoke.mjs` (ferramentas, revisão, conflito 412, captura), testes do servidor MCP, cliente MCP real (Codex/Claude Code) abrindo o PNG, Play Mode/Player (dois perfis, instâncias, disputa, falha de caminho), regressão consolidada 132–134.

## Architecture Decisions

1. **MCP fino**: cada ferramenta delega à API; sem lógica nem gravação própria.
2. **Captura**: `capture-preview.js` com a preparação compartilhada (133); uma imagem contextual identificada; detalhe só sob pedido.
3. **Importação segura**: o agente só pede aplicação pelo fluxo Unity existente (dry-run + ponte), nunca autoimporta.
4. **Catálogo de perfis reais**: banco, poço e cais usando ações do Composer, attachments e a agenda atual, com passos e tempo medidos contra o Inspector.
5. **Antiga etapa 10**: retirada; qualquer lacuna comprovada vira correção localizada na etapa que a revelou.

## Project Structure

```text
Tools/FreyjaStudioProof/
├── mcp-server.mjs / mcp-server.test.mjs          # ferramentas de perfil
├── mcp-profiles.smoke.mjs
└── README.md (autoria manual e programática, troubleshooting, rollback)

specs/134-interaction-point-mcp-ilha/{quickstart.md,report.md}
docs/freyja-studio/ (roadmap atualizado)
```
