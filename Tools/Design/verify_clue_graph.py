#!/usr/bin/env python3
"""Verifica um grafo de pistas (docs/design/grafo-pistas-*.json).

Falha (exit 1) quando: conclusão com menos de 2 rotas independentes (origin_id disjuntos),
pista inacessível (pré-requisito inexistente ou ciclo), pista cuja fonte é uma vítima possível
e é a única fonte de uma conclusão, depoimento com reliability diferente de 'true' numa alternativa,
e afirmação falsa sem refutação ou sem depoimento que a assere. Pistas com role 'trap' ou 'refuter'
não precisam estar em conclusão. Usa só a biblioteca padrão.
"""
import json, sys, itertools


def main(path):
    g = json.load(open(path, encoding="utf-8"))
    ev = {e["id"]: e for e in g["evidence"]}
    victims = set(g.get("possible_victims", []))
    errors, warnings = [], []

    # pré-requisitos e ciclos
    for e in ev.values():
        for r in e.get("requires", []):
            if r not in ev:
                errors.append({"type": "missing_requirement", "evidence": e["id"], "requires": r})
    state = {}

    def visit(i, stack):
        if state.get(i) == 2:
            return
        if state.get(i) == 1:
            errors.append({"type": "cycle", "path": stack + [i]})
            return
        state[i] = 1
        for r in ev[i].get("requires", []):
            if r in ev:
                visit(r, stack + [i])
        state[i] = 2

    for i in ev:
        visit(i, [])

    def closure(ids):
        out, todo = set(), list(ids)
        while todo:
            i = todo.pop()
            if i in out or i not in ev:
                continue
            out.add(i)
            todo.extend(ev[i].get("requires", []))
        return out

    # afirmações (claims): as falsas precisam de refutação e de depoimento que as assere
    claims = g.get("claims", [])
    for claim in claims:
        if claim.get("true") is not False:
            continue
        refuted = claim.get("refutedBy") or []
        asserted = claim.get("assertedBy") or []
        bad = [i for i in refuted + asserted if i not in ev]
        if not refuted or not asserted or bad:
            errors.append({"type": "invalid_false_claim", "claim": claim["id"], "missing": bad,
                           "refutedBy": len(refuted), "assertedBy": len(asserted)})
        for i in asserted:
            if i in ev and ev[i]["nature"] != "testimony":
                errors.append({"type": "invalid_false_claim", "claim": claim["id"], "not_testimony": i})

    used = set()
    for c in g["conclusions"]:
        alts = []
        for alt in c["alternatives"]:
            for i in alt:
                if i not in ev:
                    errors.append({"type": "unknown_evidence", "conclusion": c["id"], "evidence": i})
            ids = closure(alt)
            used |= ids
            alts.append({
                "ids": sorted(ids),
                "origins": {ev[i]["origin_id"] for i in ids if i in ev},
                "sources": {ev[i]["source"] for i in ids if i in ev},
            })
        indep = [
            (a, b) for a, b in itertools.combinations(range(len(alts)), 2)
            if not (alts[a]["origins"] & alts[b]["origins"])
        ]
        if not indep:
            errors.append({"type": "single_route", "conclusion": c["id"]})
        for alt in c["alternatives"]:
            for i in sorted(closure(alt)):
                if i in ev and "reliability" in ev[i] and ev[i]["reliability"] != "true":
                    errors.append({"type": "unreliable_in_alternative", "conclusion": c["id"], "evidence": i,
                                   "reliability": ev[i]["reliability"]})
        # rota única apoiada em vítima possível
        non_victim = [a for a in alts if not (a["sources"] <= victims)]
        if len(non_victim) < 2:
            errors.append({"type": "victim_dependent", "conclusion": c["id"]})
        for a in alts:
            if a["sources"] & victims:
                warnings.append({"type": "uses_victim_source", "conclusion": c["id"], "sources": sorted(a["sources"] & victims)})
        modes = {ev[i]["access"] for a in alts for i in a["ids"]}
        if len(modes) < 2:
            warnings.append({"type": "single_access_mode", "conclusion": c["id"], "mode": sorted(modes)})

    # início guiado (spec 162): conclusões de abertura devem sair em até 2 ações
    # (pistas marcadas "immediate" não gastam ação)
    for c in g["conclusions"]:
        if c["id"] not in g.get("start_conclusions", []):
            continue
        costs = [len([i for i in closure(alt) if i in ev and not ev[i].get("immediate")]) for alt in c["alternatives"]]
        if not costs or min(costs) > 2:
            warnings.append({"type": "slow_start", "conclusion": c["id"], "min_actions": min(costs) if costs else None})

    unused = sorted(i for i in set(ev) - used if ev[i].get("role") not in ("trap", "refuter"))
    if unused:
        warnings.append({"type": "unused_evidence", "evidence": unused})

    result = {"status": "ok" if not errors else "fail", "errors": errors, "warnings": warnings,
              "conclusions": len(g["conclusions"]), "evidence": len(ev)}
    print(json.dumps(result, ensure_ascii=False, indent=2))
    return 0 if not errors else 1


if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("uso: verify_clue_graph.py <grafo.json>", file=sys.stderr)
        sys.exit(2)
    sys.exit(main(sys.argv[1]))
