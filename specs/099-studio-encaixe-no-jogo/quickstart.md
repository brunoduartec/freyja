# Validar a R2

1. Abrir o projeto Unity 6000.3.25f1 em `main` e a cena `Freyja/Assets/_Project/Scenes/Ilha_Principal.unity`.
2. Iniciar o viewer local em `Tools/FreyjaStudioProof/` e carregar o manifesto da mesma geração Unity.
3. Em cada mão, arrastar o gizmo nos modos mover, girar e escalar; conferir que os campos numéricos acompanham a prévia. Salvar, reiniciar o serviço e reabrir. Repetir para a outra mão.
4. Gravar uma mudança conhecida por cliente local autorizado. Confirmar os mesmos valores após reiniciar. Fazer duas gravações com o mesmo ETag e confirmar conflito sem sobrescrita.
5. No Unity, selecionar o componente de atividade de Ivo na cena principal, inspecionar destino e diff, aplicar, repetir a mesma revisão e desfazer.
6. Testar referência ausente, mão indisponível, Avatar incompatível e escala inválida. Cada caso deve preservar o estado aplicado.
7. Em Play Mode, executar `collect_water` com o balde nas duas mãos, confirmar cleanup normal e cancelamento, e executar pesca para regressão.
8. Executar os testes do simulador e os testes Unity relevantes. Registrar saída e limitações em `report.md`.
