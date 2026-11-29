# Pesquisa · Freyja Studio R1

## Exportação Humanoid

**Decisão.** Primeiro testar UnityGLTF fixado, com exportação de Animator no Editor. A documentação upstream lista Unity 6 e Built-in e descreve bake Humanoid no rig alvo. Exportar estados individuais, velocidade 1, loop/root motion explícitos e associação ao subasset original.

**Alternativa.** Se falhar em Unity 6000.3.25f1, uma tentativa de bake dos TRS das poses avaliadas no Avatar. A tabela do glTFast consultada lista suporte a animações na leitura, mas não export Mecanim.

**Estado atualizado.** UnityGLTF 2.25.1 está instalado no worktree e produziu os GLBs com os dois clips para a geração local 71ffd0b6998747ef88ada08f27d76e00. O viewer carrega ambos. O uso local dos assets nesta prova foi autorizado pelo usuário; nenhum GLB ou captura foi enviado a serviço externo.

## Amostras e identidade

Candidatos: Armature|PickUp_Table da UAL de Quaternius, estado Water_Collect, e HumanF@Fishing01 - Loop, estado Fishing_Loop da pesca existente. Relatório 096 registra o clip de pesca como Humanoid de 4 s. GUID e file ID foram relidos no manifesto; IDs Unity permanecem strings decimais para preservar 64 bits.

License.txt da UAL diz CC0. A página oficial de Human Crafting Animations FREE lista a Standard Unity Asset Store EULA; o pacote local não contém uma cópia da licença ou prova do assento/entitlement usado para obter o asset. A prova usa os clips localmente; não redistribuiu GLBs/capturas nem enviou conteúdo de pesca a serviço externo. “Low Poly Game” do prompt continua sem identificação. Se o balde 097 não estivesse disponível, a vara própria da 096 seria alternativa a aprovar, pois muda o aceite.

## Relação prop/osso

O teste copia o prefab e FBX `WaterBucket` da branch local 097 para `Freyja/Assets/_Project/Art/Props/StudioProof/`. Hashes SHA-256 do prefab, FBX e dois `.meta` coincidem com a origem; GUID do prefab é `5868d96a41fcf4f5f9b54b04aaaf5c3e`. Não foram incorporados commits da 097. O runtime instancia o prefab sob `Animator.GetBoneTransform(RightHand)` e aplica TRS local, preservando raiz e ancestrais. O baseline é escala 0,01; o candidato visual aprovado para esta prova é 0,015.

## Coordenadas e critérios

glTF usa coordenadas destras e unidades métricas. Nesta geração UnityGLTF 2.25.1, a reflexão correta é em X: posição Unity→GLB `(-x, y, z)` e quaternion `(x, -y, -z, w)`, com inversa idêntica. O documento persiste quaternion XYZW. Limites de referência: 5 mm, 1 grau e 1% de escala relativa. A comparação numérica passa; handle landmarks e adequação visual da pega seguem sem aprovação.

Fontes: [glTF 2.0](https://registry.khronos.org/glTF/specs/2.0/glTF-2.0.html) · [Three.js AnimationMixer](https://threejs.org/docs/pages/AnimationMixer.html)

## Evidência visual no viewer (28/11/2026)

No GLB carregado pelo Three.js, aplicar diretamente o TRS Unity manteve o balde ocluído no torso. Refletir X para posição/quaternion na visualização fez o balde aparecer junto à mão em Fishing01 a 0,661 s e PickUp_Table a 0,246 s. O documento continua armazenando os valores Unity e o aplicador Unity usa esses valores diretamente.

O balde permanece parcialmente ocluído na pose t=0. A página e o relatório Unity agora cobrem dez tempos correspondentes; os renders Unity estão em `Tools/FreyjaStudioProof/previews/captures/`. A comparação numérica está dentro das tolerâncias. Falta salvar screenshots do browser com câmeras pareadas em todos os dez tempos e identificar landmarks reais da alça antes de aprovar CS-02.

## Métricas do relatório Unity (28/11/2026)

O documento local contém TRS alterados em relação ao baseline. O applier os aplica ao prop na PreviewScene descartável e mede apenas essa instância Unity. O campo localPositionDeltaFromBaseline é a distância entre valores locais e não recebe unidade efetiva porque ignora a escala 100x do osso. Cada amostra também registra appliedCharacterSpacePositionDeltaFromBaselineMeters, calculado com hand.TransformPoint para as posições editada e baseline e comparado após remover a raiz do personagem. Isso incorpora a escala do osso/pais no espaço do personagem. O relatório inclui ainda appliedLocalPositionDeltaFromBaseline como diagnóstico do delta local.

Os dois pontos comparados são centros inferior e superior da AABB da malha, não landmarks selecionados da alça. Relatório Unity e comparação browser têm dez pares clip/instante; os máximos medidos foram mão 1,816 mm/0,2973°, prop 1,671 mm/0,2973°, escala relativa 0,0001602% e AABB 2,495 mm. O resultado permanece parcial pela falta de landmarks e de imagens browser pareadas.

## Captura e base

Não foi usado cliente de análise de imagem externo. As imagens da prova foram renderizadas localmente pelo Unity e inspecionadas localmente; nenhuma imagem de pesca foi transmitida.

O worktree 098 parte de main, commit 242b561, que inclui pesca e perfil de animação, mas precede o balde da 097. Os arquivos de origem e `.meta` foram comparados por hash e coincidem; a cópia temporária fica isolada nesta branch. Nenhuma captura foi transmitida a serviço externo.
