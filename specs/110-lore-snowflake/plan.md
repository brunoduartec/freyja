# Implementation Plan: Base de Lore de Freyja em Snowflake

**Branch**: `110-lore-snowflake` | **Date**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Input**: Feature specification from `/specs/110-lore-snowflake/spec.md`

## Summary

Criar uma base editorial de Lore na raiz do repositório, com orientação curta e nove JSONs que acompanham o fluxo Snowflake de Arreal e mantêm um mapa adaptável da Jornada do Herói. O conteúdo inicial vem do GDD; fatos, crenças, hipóteses, propostas e pendências permanecem distinguíveis e rastreáveis.

## Technical Context

**Language/Version**: JSON padrão e Markdown
**Primary Dependencies**: Nenhuma
**Storage**: Arquivos versionados no Git
**Testing**: Sem suíte de testes; validar sintaxe com parser JSON e revisar origem/categoria contra GDD
**Target Platform**: Repositório de autoria; fora do runtime Unity
**Project Type**: Documentação narrativa estruturada
**Performance Goals**: Abrir e editar os documentos em editor de texto comum
**Constraints**: Não alterar cânone nem GDD; não introduzir dependências; identificar fonte e estado de decisão
**Scale/Scope**: Uma orientação, oito etapas Snowflake e um arquivo da Jornada do Herói

## Constitution Check

- **GDD guarda decisões**: PASS. GDD é a fonte inicial; nenhuma mudança nele está no escopo.
- **Separar observação, depoimento e hipótese**: PASS. O esquema prevê categoria, decisão e fonte para as afirmações.
- **Entrega retomável e verificável**: PASS. Há nomes, ordem e campos explicados, mais quickstart de validação.
- **Unity/Blender**: N/A. Não há cena, código ou asset.

## Project Structure

### Documentação desta entrega

```text
specs/110-lore-snowflake/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
└── tasks.md
```

### Artefatos narrativos

```text
Lore/
├── README.md
├── jornada_heroi.json
└── snowflake/
    ├── 00_brainstorm.json
    ├── 01_resumo.json
    ├── 02_estrutura.json
    ├── 03_personagens.json
    ├── 04_sinopse.json
    ├── 05_fichas_personagens.json
    ├── 06_cenas.json
    └── 07_cenas_detalhadas.json
```

**Structure Decision**: Os artefatos ficam em `Lore/` na raiz para manter as fontes de autoria fora de `Freyja/Assets/`. Cada arquivo corresponde a uma etapa editorial independente; `jornada_heroi.json` conecta movimentos da jornada a eventos confirmados ou pendentes.

## Decisões de implementação

1. Usar o envelope descrito em `data-model.md`; manter nomes de campos em português e categorias controladas.
2. Preencher os arquivos com afirmações sucintas rastreáveis às seções do GDD. O protagonista e os dois amigos ficam como papéis sem nomes até decisão autoral.
3. Incluir eventos principais confirmados: chegada dos visitantes, ameaça de possessão/morte, maldição e festa de ações de graças como condição de encerramento.
4. Marcar como pendentes o acontecimento inicial concreto, motivo para permanecer, picos dramáticos específicos, identidade do idoso e estágios sem evento aprovado.
5. Não criar contratos de API, schemas de runtime ou testes automatizados; não há consumidor de código nesta entrega.

## Complexity Tracking

Sem violações da constituição.
