# Validação em Play Mode

Ilha Principal no Unity 6000.3.25f1. O Input System abriu e fechou a UI e a coleta usou os três objetos da cena diretamente via rotina do inventário. O Console registrou mensagens do UnityGLTF na inicialização e a exceção conhecida do indexador Unity Quick Search. Compilação concluída e fluxo passou em ambos os formatos.

- 16:9 · [Preenchido](16x9-itens.png) e [vazio](16x9-vazio.png)
- 16:10 · [Preenchido](16x10-itens.png) e [vazio](16x10-vazio.png)

```text
PASS controle após iniciar
PASS I abre inventário vazio e pausa
PASS Esc retoma controle
PASS coleta dos três objetos da cena
PASS dois carretéis e uma boia
PASS inventário preenchido reabre
PASS moldura e dois ícones importados
PASS I fecha e retoma controle
```
