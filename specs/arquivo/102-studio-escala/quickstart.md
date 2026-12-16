# Roteiro de validação

1. Abrir a janela de exportação no Unity 6000.3.25f1. Conferir balde, vara, altura de Ivo e proporções. Anotar X/Y/Z dos props antes de aplicar a escala. Conferir as dimensões isoladas com os mesmos eixos e pivôs da tabela.
2. Definir um fator de demonstração de 0,5× para um prop e conferir as dimensões pela metade. Guardar, fechar e reabrir a janela. Confirmar o mesmo valor. Em cópia de validação, renomear um asset com perfil e alterar sua geometria. Conferir identidade, fator conservado e medidas atualizadas.
3. Gerar prefab e GLB de cada prop em destinos de validação. Conferir limites com tolerância de 1% por eixo mensurável, origem da pega, orientação e materiais. Repetir uma exportação com o fator já salvo. Simular falha no destino e conferir que a saída anterior permanece válida.
4. Selecionar um terceiro modelo, um prefab sem malha e fatores `0` e `-1`. Conferir independência dos perfis, mensagens de indisponibilidade e bloqueio do preparo inválido.
5. Em cópia descartável da amostra, selecionar uma variante e publicar pelo fluxo R4. Iniciar o Studio com `npm start` em `Tools/FreyjaStudioProof`. Confirmar o diagnóstico para o encaixe anterior, arquivar o documento da cópia e criar uma revisão para a variante. Conferir Ivo, o prop preparado e a escala de encaixe independente no gizmo.
6. Conferir compilação e Console no Unity. Registrar medidas, valores salvos, comparação com o GLB e verificações da R4 em `report.md`.
