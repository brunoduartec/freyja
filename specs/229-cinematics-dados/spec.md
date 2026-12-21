# 229 · Cinematics em dados

*21/12/2026 · Primeira etapa do [plano de cinematics](../../PLANO-CINEMATICS.md), aprovada pelo usuário.*

## Objetivo

Descrever cada cinematic num asset de dados (planos, atores, gestos, olhar, falas e fades) e tocá-la com um executor reutilizável. Migrar para esse formato as duas cenas da M01 (C01 *Trinta e três* e C02 *Discussão no cais*) e aplicar os ajustes do plano.

## Escopo

- `CinematicScript` (ScriptableObject em `Resources/Cinematics/`): planos relativos a uma âncora, atores por papel, batidas (`Clip`, `Turn`, `Look`, `Exit`) e falas.
- `CinematicTake` + `CinematicActor`: clonam o visual dos atores, escondem os originais e tocam gestos com mistura sobre o Animator, olhar da cabeça e giro. Tudo é desfeito no fim.
- `OpeningSequence` passa a tocar C01 e C02 pelos assets, mantendo pulo, relógio parado, objetivo e conversa com Nuno.
- Ajustes: contagem legível no primeiro plano, um gesto por fala com as animações UAL já importadas, olhar entre interlocutores e plano geral da C02 mais curto.

## Fora do escopo

Gatilhos por zona ou hora (C03 em diante), clips novos, áudio (spec 228) e mudanças na cena.

## Aceite

1. Compila sem erros novos no Console.
2. Em Play Mode, C01 e C02 tocam do início ao fim com a câmera real, legendas e gestos visíveis. Pular com Espaço devolve o controle com o objetivo.
3. Ao fim de cada cena, os clones somem e os originais voltam a aparecer. Ler o aviso de novo não repete a C02.
4. Capturas antes e depois em `output/229-*`.

## Validação (21/12)

- **Compilação:** sem erros novos no Console. Só restam os avisos antigos do UnityGLTF.
- **C01 em Play Mode, câmera real:**
  - Artur aponta um a um para Lara, Nilo e Breno, e a cabeça acompanha cada um.
  - Depois vêm o plano de frente e o aviso.
  - No fim natural e ao pular, as 4 cópias somem, nenhum personagem fica escondido, o modal é liberado e o objetivo fica armado ("Examine o aviso de embarque no galpão do cais.").
- **C02:**
  - Artur aponta e Nuno abre os braços.
  - Artur nega com a cabeça e fala com as mãos. Nuno se vira para Nilo e a conversa abre com as 2 cópias em cena.
  - Ao encerrar a conversa, tudo volta ao estado anterior.
- **Evidências:** `output/229-C01-antes.png`/`-depois.png` e `output/229-C02-antes.png`/`-depois.png`.

**Limitações**
- Os gestos vêm da biblioteca UAL. O apontar é `Punch_Jab` desacelerado, e ainda não existe um clip de contar.
- Moradores com rotina ainda podem cruzar o plano.
- O cartão do objetivo só aparece com o cursor capturado, como antes. Nos testes por script o Editor ficou em segundo plano.
- A trava contra repetir a C02 continua em `IslandInterfacePanels`. Ela não foi alterada e não foi testada pela tecla E.
