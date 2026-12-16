# Research: Primeira atividade profissional de NPC

## Decisões

- **Atividade**: conservar `fish`, já declarado em `Freyja/Assets/_Project/NpcScheduling/Data/activities.json`; o Game Designer confirmou que a receita não existe ainda. `fisherman.json` e `demo_fisherman.json` são dados de demonstração; não provam NPC ativo.
- **Pacote**: a página oficial autenticada do Unity Asset Store identifica *Human Crafting Animations FREE*, Kevin Iglesias, versão 2.2, 9.8 MB, licença Extension Asset e preço FREE. A lista pública declara pesca com throw, waiting loop, fighting e pulling out; 118 arquivos, variantes masc./fem. e retarget Humanoid. Após aprovação explícita da EULA, a Unity Asset Library oficial importou 9 FBX de pesca feminina (5,931,037 bytes), sem sobrescritas, para `Freyja/Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing/`.
- **Clip principal**: selecionar `HumanF@Fishing01 - Loop.fbx` (GUID `fa330eb5470c2e441929ad836b5b2ac7`); o Unity Editor confirma duração 4 s, `isLooping=true`, `isHumanMotion=true`, Humanoid, scale 1, importAnimation=true e `hasMotionCurves=false`. `HumanF@Fishing01 - Begin/Stop.fbx` estão importados para a entrada/saída. O Avatar de cada um dos três NPCs ativos é válido Humanoid e tem ossos das duas mãos. Isto confirma configuração, ainda não confirma reprodução visual em Play Mode. Usar fighting/pull somente se necessários.
- **Destino**: os contratos/reports anteriores e inspeção do Game Designer dizem que não há Smart Object com `fish`; os testes anteriores validam zero candidatos. Configurar slot real do cais apenas após examinar hierarchy e superfície navegável na cena principal.
- **Ferramenta**: existe `FishingFloat.fbx`, mas não vara. A avaliação recomenda uma vara geométrica low poly. Não usar o float como substituto visual. O contrato anterior não oferece attachment; verificar prefab/osso de mão e criar a menor operação de equip/desequip integrada à receita se confirmado.
- **Vara criada**: `Freyja/Assets/_Project/Art/Props/Fishing/LowPolyFishingRod.prefab`, mesh `FishingRodMesh.asset` e materiais Unity nativos `FishingRod_Grip.mat`, `FishingRod_Wood.mat` e `FishingRod_Tip.mat`. Produzidos proceduralmente no Unity MCP com primitives/malha low poly; pivô no grip e comprimento aproximado de 1.48 m. Sem conteúdo de terceiros, Blender ou créditos Tripo AI. `.meta` gerados pelo Unity e mantidos.
- **Agenda/editor/monitor**: `fish` deve ser descoberto dinamicamente pelo Schedule Editor quando receita e destino confirmarem executabilidade. Rotina ativa deve ser salva como JSON canônico e carregada no próximo início de Play Mode. Diagnóstico será obtido de `NpcDebugDiagnostics`/Debug Monitor existente.
- **Validação**: referência para ownership/ordem é `specs/087-npc-activity-execution-core/contracts/execution-contract.md`; animação em `specs/091-npc-animation-system/contracts/npc-animation-contract.md`; editor em `specs/095-npc-schedule-editor/contracts/editor-data-contract.md`. Reserva precede movimento e é liberada somente pela execução que a adquiriu.

## Alternativas consideradas

- **Atividade diferente com clip local**: rejeitada por enquanto; não foi encontrado um clip local real de trabalho mais simples, e pesca já está catalogada.
- **Substituir fishing por idle/sit**: rejeitado; não demonstraria novo comportamento profissional.
- **Asset pago/Tripo AI/URL de download não oficial**: fora do escopo e explicitamente proibido.
- **Criar framework de sockets/equipamento ou IK**: rejeitado; implementar no máximo uma referência local de mão/prop se necessária.

## Riscos/pendências

- A Asset Library importou o grupo `Fishing`, sem a versão masculina, modelos demonstrativos ou outros arquivos do pacote.
- Apesar da importação humanoide declarada no ModelImporter, compatibilidade dos Avatars, loop e root motion ainda precisam de evidência no Editor/Play Mode.
- A cena pode não oferecer área navegável suficiente para o slot do cais; se não houver ponto real seguro, registrar o bloqueio em vez de usar mock como aceite.
