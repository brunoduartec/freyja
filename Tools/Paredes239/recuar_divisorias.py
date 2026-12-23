"""Mantém as pontas das divisórias no meio das paredes externas de 20 cm."""

RECUO = 0.10
TOLERANCIA = 0.005
MODULO = 1.8


def recuar_divisorias(instancias, largura, profundidade):
    for peca in instancias:
        if peca["asset"].rsplit("/", 1)[-1] not in ("divisoria", "divisoria_vao"):
            continue
        giro = peca["yaw"] % 360
        eixo, limite = ("x", largura) if giro in (0, 180) else ("y", profundidade)
        sentido = 1 if giro in (0, 90) else -1
        origem = peca[eixo]
        comprimento = MODULO * peca.get("sx", 1)
        ponta = origem + sentido * comprimento
        inicio, fim = sorted((origem, ponta))
        inicio_recuado = RECUO if abs(inicio) < TOLERANCIA else inicio
        fim_recuado = limite - RECUO if abs(fim - limite) < TOLERANCIA else fim
        if inicio_recuado == inicio and fim_recuado == fim:
            continue

        # Pontas curtas já inteiras dentro da parede mantêm comprimento e colisor.
        if comprimento < 0.15:
            fim_recuado = inicio_recuado + comprimento if inicio_recuado != inicio else fim_recuado
            inicio_recuado = fim_recuado - comprimento

        peca[eixo] = round(inicio_recuado if sentido > 0 else fim_recuado, 3)
        peca["sx"] = round((fim_recuado - inicio_recuado) / MODULO, 3)
