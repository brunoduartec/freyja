# Validação do piloto B2

[Cena principal](../../Freyja/Assets/_Project/Scenes/Ilha_Principal.unity) · [Prefab B2 modular](../../Freyja/Assets/_Project/Prefabs/B2_Modular_158.prefab) · [Fonte Blender](../../Source/Blender/B2Modular158/B2Modular.blend)

## Comparação no lote

[Fachada anterior](evidencias/b2-anterior-fachada.png) · [Fachada modular](evidencias/b2-modular-fachada.png) · [Interior no jogo](evidencias/b2-modular-interior.png) · [Corredor no jogo](evidencias/b2-modular-rota-quarto.png) · [Planta e rota](evidencias/planta-b2.png)

As fachadas foram capturadas pela câmera do jogo em Play Mode, com o
mesmo enquadramento. A vista interna usa essa câmera reenquadrada no
ensaio. A B2 modular tem planta nominal de 5,40 × 3,60 m, cobertura mais
baixa e acabamento de reboco mais uniforme que o modelo anterior.
A referência visual da casca antiga mede cerca de 5,74 × 4,38 m, incluindo
os relevos da malha. A posição e o eixo da entrada foram preservados.
A fonte foi adaptada a partir da biblioteca da spec 152, com módulos de
parede, esquadria, piso e cobertura vindos dos estudos do kit. O prefab
refere 33 famílias de FBX em 71 instâncias. O assentamento final está a
0,025 m acima da origem do lote, sem alteração de escala.

## Interior e percurso

A planta tem dois quartos, dois leitos na cama de Nuno e Lídia e um leito
no quarto da Bia. Mesa e preparo ocupam a faixa frontal. A cadeira na
lateral está orientada para a mesa de conferência. A faixa transversal
até o quarto da Bia mede no mínimo 0,77 m entre a mobília frontal e a
divisória, na geometria da fonte Blender.

O [relatório da prova em Play Mode](evidencias/b2-play-mode.json) registra
caminhada, corrida, porta fechada, painel, janela, trajeto até o quarto
da Bia e retorno, e a casa anterior restaurada. O ensaio envia comandos
ao controlador do jogo com salto desabilitado. O personagem testado usa
raio de 0,30 m. Os sete ensaios passaram. A ida ao quarto da Bia e
a volta ao caminho levaram 5,60 s, com os sete marcos apoiados e
zero quadros sem apoio na soleira. A validação se limita aos percursos e barreiras
instrumentados. As rotinas dos moradores, o uso de cada móvel e a
permanência da montagem dependem de avaliação posterior.

## Reversão e diagnóstico

O menu **Freyja → Piloto B2** alterna as duas configurações. A cena é
salva com a casa anterior ativa e a modular disponível para revisão.
O lote, o ponto `Door023` e as referências da casa anterior foram
preservados. A checagem do Console na cópia isolada confirmou compilação
sem erros. As mensagens de metadados ausentes no pacote imutável
`org.khronos.unitygltf` também apareceram no ensaio inicial.
