# Plano de implementação · Prova do encaixe no rig de Ivo

**Branch** `098-studio-prova-encaixe`  
**Data** 28/11/2026  
**Spec** [spec.md](spec.md)  
**Decisões da revisão** [roadmap Freyja Studio](../../../../docs/freyja-studio/FREYJA_STUDIO_ROADMAP.md) · [parecer arquitetural](../../../../docs/freyja-studio/FREYJA_STUDIO_ARCHITECTURE_REVIEW.md)

## Resumo

Construir um provador local de uso único: um exportador de teste do Unity produz uma cópia GLB do Avatar com dois clips, e uma página Three.js reproduz as poses, anexa o balde por um mapa de rig, aceita um ajuste local, grava o documento no workspace de teste e devolve a transformação a uma instância descartável no Unity. Medir mão, prop e dois marcadores da alça em amostras de tempo iguais antes e depois. Esta entrega responde se o preview pode fundamentar a autoria. Não cria ainda uma aplicação de produção.

## Contexto técnico

**Engine e projeto**: Unity 6000.3.25f1, Built-in, projeto em `Freyja/`.  
**Integração**: pacote Pipeline 1.0.0 em `Packages/manifest.json`.  
**Exportação**: avaliar UnityGLTF versionado, exportador de Animator no Editor com clips Humanoid aplicados ao Avatar. Nenhum exportador glTF está instalado na base. Interromper após um único caminho compatível.  
**Visualizador**: HTML, CSS e JavaScript ES modules, Three.js e GLTFLoader/Mixer. Sem React e sem backend. Uma página local em servidor de desenvolvimento serve os arquivos e o serviço temporário de leitura/escrita do documento.  
**Persistência**: arquivos de amostra em pasta fora de `Assets/` no workspace isolado. IDs GUID e file ID como texto decimal assinado. Nenhuma gravação na cena principal ou nos FBXs de origem.  
**Validação**: Unity Editor do worktree isolado para exportação, compilação, leitura de transformações e teste final. Navegador local para carregar GLB, controlar playback e salvar/reabrir o documento. Relatório e capturas versionáveis em `specs/098-studio-prova-encaixe/evidence/`.

## Compatibilidade constitucional

- Preserva Unity e Blender como ambientes de autoridade. A geometria não é editada no Blender nesta prova.
- A medição visual usa o mesmo Avatar e câmera documentada, reconhecendo diferenças de renderização.
- Mantém modificações locais da branch 097 fora desta feature.
- Associa cada aceite a evidência reproduzível.
- A base remota de 098 parte da entrega 096 e não contém o balde da 097. Confirmar o destino de aplicação. Se a aprovação do balde depender da 097, importar o prefab com GUID e par `.meta` da árvore de trabalho aprovada para o worktree de prova como ativo temporário de teste, fora do commit da base. A 097 ainda pode evoluir e não deve ser integrada automaticamente. Se seu asset não estiver aprovado ou acessível, usar a vara de pesca própria da 096 e registrar que a prova deixa de atender o requisito do balde.
- Acesso por agente de imagem usa apenas material com direito de uso confirmado. O cliente é uma checagem informativa, não a prova de fidelidade.

## Fase 0 · pesquisa e decisões

| Pergunta | Decisão de planejamento | Evidência/limite |
|---|---|---|
| Exportação Humanoid em Unity 6000.3 e Built-in | UnityGLTF é o primeiro candidato: a documentação atual descreve Unity 6, exportação de Animator no Editor e bake Humanoid no rig alvo. Fixar uma release durante a implementação e testar controller temporário com estados individuais em velocidade 1. | Não comprova compatibilidade local, duração idêntica ou fidelidade. Se o caminho falhar, uma tentativa de bake das poses avaliadas em Unity usa os mesmos critérios. |
| Fonte dos dois clips | UAL Quaternius `Armature|PickUp_Table`, movimento de `water_collect`, e `HumanF@Fishing01 - Loop`, movimento `Fishing_Loop` já usado na 096. | GUIDs e IDs anotados na pesquisa. Confirmar produto “Low Poly Game”, disponibilidade local e termos de conversão/distribuição e do acesso por agente. A licença CC0 da UAL não se estende ao segundo fornecedor. |
| Balde real na branch | O prefab e os offsets conhecidos existem no worktree local da 097. A branch nova parte da 096. | Copiar para teste os arquivos próprios com `.meta` somente se estiverem aprovados e disponíveis. Não incorporar automaticamente os commits da 097. |
| Conversão e tolerâncias | Referência de Unity em espaço de personagem. Comparar transformações físicas da mão/prop e dois pontos distintos na alça. Usar transformação de base medida, inclua hierarquia/pivô e preserve escala local 0,01. | Os limites da spec, 5 mm, 1 grau e 1% por eixo, precisam ser conferidos com as dimensões e a pega antes de declarar o resultado. |
| Viewer e captura | Uma página e um renderer; amostras persistidas fora de Assets. Fixar câmera, revisão e instantes. Tentar captura com o recurso existente autorizado, ou gravar as imagens por navegador local para relatório. | Nenhum MCP de navegador nem cliente de agente está em operação garantida nesta branch. Sem acesso visual, documentar exatamente a limitação. |

## Fase 1 · desenho e contratos

**Amostra Unity.** Duplicar o prefab de Ivo para uma cena de teste descartável. Criar Animator temporário com um estado simples por clip, velocidade 1, loop correspondente e root motion explícito igual ao observado. Exportar personagem, esqueleto e os dois clips à pasta de preview. Manter um manifesto com geração, ferramenta/release, GUID/local ID, Avatar, caminho do osso semântico, nó GLB, duração, root motion, escala, hierarquia e hashes. Descartar saída incompleta. Assets comerciais não entram no repositório nem são oferecidos ao cliente de agente.

**Referência Unity.** Em pontos determinísticos, avaliar o mesmo Avatar e registrar world/local transforms da raiz, mão direita, raiz do prop e dois pontos sob a alça, convertidos a espaço da raiz do personagem. Validar mãos ausentes, ids não resolvidos e valores não finitos antes de exportar. Marcar o instante e estado de loop em cada linha. A comparação Unity não deve depender do GLB importado.

**Página.** Uma tela mostra personagem, árvore de osso e prop. Controlos de play, pausa, loop e tempo numérico/scrub. Painel editável de posição e rotação local; scale bloqueada na amostra inicial. O mapa de rig ancora o prop ao equivalente à mão direita e a transformação de raiz aplicada pelo jogo é reproduzida. Persiste num JSON de teste cujo asset/clip/osso usam IDs literais como strings. Um servidor local simples permite salvar e reabrir fora da pasta Unity. A resposta contém erro e revisão do arquivo.

**Aplicador/medidor.** Um comando do Editor lê o documento de teste, valida todas as referências e aplica a um objeto instanciado na cena temporária. Uma operação falha antes de alterar objetos quando qualquer referência é inválida. Capturar medições pelo mesmo mapa de pontos nas amostras especificadas. Remover instâncias temporárias após execução. Não salvar assets ou cenas de produção.

**Unidades e medição.** Exportador e loader publicam explicitamente a conversão de base e sua inversa. Usar XYZ, unidades métricas, quaternion XYZW normalizado e pais preservados como valores de teste. A medição de distância usa pontos transformados em espaço local da raiz do personagem. Distância angular deve considerar os sinais de quaternion equivalentes. Registrar escala de cada ancestral para localizar divergências. A equivalência visual é julgada em capturas pareadas, sem exigir igualar pixels entre renderizadores.

**Estrutura proposta**:

```text
specs/098-studio-prova-encaixe/
  research.md
  data-model.md
  quickstart.md
  contracts/
    preview-manifest.md
    attachment-test-document.md
Freyja/Assets/_Project/Editor/FreyjaStudioProof/  # exportador e aplicador descartáveis do Editor
Tools/FreyjaStudioProof/                           # página e servidor local temporário
specs/098-studio-prova-encaixe/evidence/             # relatório e capturas permitidas
```

Usar `Assets/_Project/Editor/` e não alterar cenas de jogo. O cliente web e os dados temporários não dependem de ativos serem endereçáveis como recursos do jogador. A dependência experimental deve ser removida ou permanecer somente na ferramenta de prova, conforme aceite e decisão posterior.

## Portões e riscos

1. **Entrada** — inspecionar branch/base aprovada, pacote de cada amostra e direitos. Confirmar Ivo, clips, prefab e IDs. Se o balde da 097 não estiver disponível, solicitar replanejamento da amostra em vez de substituir silenciosamente.
2. **Exportação** — um clip Humanoid em cada fornecedor reproduz no browser no Avatar de destino. Root motion, duração, mão e escala estão explicados. Se não reproduzir, interromper o viewer e tentar bake avaliado único.
3. **Retorno** — um offset assimétrico e uma rotação composta persistem, reabrem e voltam ao Unity de teste. Mão, prop e pontos de alça dentro dos limites confirmados.
4. **Entrega** — relatório registra go/no-go por pacote e a decisão. Nenhuma alegação de compatibilidade global, bibliotecas futuras ou acesso de agente sem evidência.

## Custo e complexidade

Este é um viewer de teste isolado com duas amostras e uma gravação local. Sem backend de produção, catálogo geral, autenticação, Compose, sincronização push, perfis multi rig, suporte a múltiplos props, assets redistribuídos ou MCP de autoria. Três.js responde ao preview, enquanto Unity continua a referência de animação e o validador da aplicação.

## Estrutura de arquivos

O plano é dono do diretório `specs/098-studio-prova-encaixe/`, do editor de prova sob `Freyja/Assets/_Project/Editor/FreyjaStudioProof/`, da ferramenta sob `Tools/FreyjaStudioProof/` e das evidências sob `specs/098-studio-prova-encaixe/evidence/`. Não modifica cenas, contratos de atividade, assets do jogo ou fontes de fornecedor.
