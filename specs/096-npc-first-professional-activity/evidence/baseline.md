# Baseline da cena e dos assets

## Unity MCP

- Projeto conectado: `Freyja/Freyja`, Unity `6000.3.25f1`.
- Cena aberta/ativa: `Assets/_Project/Scenes/Ilha_Principal.unity`, Edit Mode, limpa, sem cena auxiliar.
- Hierarquia contém Ivo, Helena e Luana Batista com `NavMeshAgent`, `IslandWaypointWalker`, `SmartObjectReservationOwner`, `NpcAnimationDriver`, `NpcUnityActivityPorts` e `NpcActivityController`.
- O driver `Waypoints da ilha` referencia `Assets/_Project/Data/IlhaWaypointNavigation.asset`; `IslandWaypointNetwork.IsReady` fica falso em Edit Mode. NavMesh real precisa ser confirmado em Play Mode.
- Smart Objects atuais visíveis são `NPC Integration Bench — West/East`; nenhum slot está no cais. O cais de pedra tem collider no convés ao nível aproximado `y=1.8`; a configuração de navegação anterior define `Píer — convés=(-36.73,1.84,-55.8)` e `Píer — saída=(-32.5,1.87,-41.5)`.
- Captura de baseline de Scene View: consulta encontrou a praça; Game View mostrou o protagonista na costa. Essas capturas não são evidência da atividade de pesca.

## NPCs e rig

Leitura via Unity MCP `script_eval` das referências reais na cena:

| NPC | Avatar | válido | humanoide | mão direita/esquerda |
|---|---|---:|---:|---|
| Ivo Batista | `IvoBatistaAvatar` | sim | sim | presentes |
| Helena Batista | `HelenaBatistaAvatar` | sim | sim | presentes |
| Luana Batista | `LuanaBatistaAvatar` | sim | sim | presentes |

## Pacote e clips (após importação oficial)

Pasta: `Assets/Kevin Iglesias/Human Animations/Animations/Female/Work/Fishing/`. `ModelImporter.animationType=Human`; cada FBX selecionado contém clip não preview, Humanoid. Verificação Unity MCP:

| Clip | GUID do FBX | Duração | Loop | Motion curves |
|---|---|---:|---:|---:|
| `HumanF@Fishing01 - Begin` | `dcd382bc710f9e145be168b4fc0473f2` | 0,5 s | não | não |
| `HumanF@Fishing01 - Loop` | `fa330eb5470c2e441929ad836b5b2ac7` | 4,0 s | sim | não |
| `HumanF@Fishing01 - Stop` | `45ad824ed003504429169c12c75109e7` | 0,5 s | não | não |

O loop é o clip principal. Begin/Stop são transições curtas da mesma sequência, não novas atividades.

## Console baseline

Unity Console MCP antes das mudanças de código: `compilationFailed=false`, `consoleErrors=20`, `consoleWarnings=1`, `consoleLogs=24`. A contagem de erros já existia antes das alterações desta feature e inclui tráfego do Unity Pipeline; não foi limpa. Comparar nova compilação pela sessão/cursor posterior, sem atribuir os erros preexistentes à pesca.
