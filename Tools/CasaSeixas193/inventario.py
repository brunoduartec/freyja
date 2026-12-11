"""Soma a Casa Seixas (spec 193) ao inventário de interiores (spec 184). Rodar na raiz do repositório, uma vez."""
import csv, json, collections
CSV = "specs/184-inventario-interiores/inventario-interiores.csv"
FOLDERS = dict(b2="B2Modular158", cais="CaisModular171", a="ArmazemModular172", m="CasaMarcal173", g="CasaGomes176",
               s="Salao178", f="CasaFaria185", c="CasaMoura186", k="CasaCosta190", t="CasaBatista189", n="CasaNeves187", p="Padaria181", v="Venda177", q="CasaNogueira192", x="CasaSeixas193")
HOUSE = "Casa Seixas"
inst = json.load(open("Freyja/Assets/_Project/Art/Environment/CasaSeixas193/montagem.json", encoding="utf-8"))["instances"]
count = collections.Counter(i["asset"] for i in inst)
rows = list(csv.reader(open(CSV, encoding="utf-8")))
head, body = rows[0], rows[1:]
NEW = [  # nome, categoria, origem, asset, fonte
    ("mapa calhas", "trabalho/oficina", "modelado nas specs", "x/mapa_calhas", ""),
    ("mesinha caderninho", "quarto", "modelado nas specs", "x/mesinha_caderninho", ""),
    ("bau", "quarto", "modelado nas specs", "x/bau", ""),
]
# Peças da biblioteca 152 que já têm linha "só na biblioteca": a linha passa a apontar para o FBX exportado.
LIB = {"x/cesto_ovos": "Interior | cesto de ovos"}
dims = {"cesto_ovos": (.48, .46, .17), "mapa_calhas": (1.1, .06, .85), "mesinha_caderninho": (.55, .42, .81), "bau": (.94, .52, .51)}
path_of = lambda a: f"Art/Environment/{FOLDERS[a.split('/')[0]]}/{a.split('/')[1]}.fbx"
updated = []
for r in body:
    for a, n in count.items():
        if a.startswith("x/"):
            continue
        if path_of(a) in [p.strip() for p in r[3].split(";")]:
            uses = [u for u in r[7].split("; ") if u]
            uses.append(f"{HOUSE} {n}")
            r[7] = "; ".join(sorted(uses, key=lambda u: u.rsplit(" ", 1)[0]))
            r[8] = str(int(r[8] or 0) + n)
            updated.append(r[0])
for a, fonte in LIB.items():
    r = next(r for r in body if r[10] == fonte)
    w, d, h = dims[a[2:]]
    r[3], r[4], r[5], r[6], r[7], r[8] = path_of(a), str(w), str(d), str(h), f"{HOUSE} {count[a]}", str(count[a])
    updated.append(r[0])
for name, cat, orig, a, fonte in NEW:
    w, d, h = dims[a[2:]]
    row = [name, cat, orig, path_of(a), str(w), str(d), str(h), f"{HOUSE} {count[a]}", str(count[a]), "193", fonte]
    last = max(i for i, r in enumerate(body) if r[1] == cat)
    body.insert(last + 1, row)
with open(CSV, "w", encoding="utf-8", newline="") as f:
    csv.writer(f, lineterminator="\n").writerows([head] + body)
print(len(body), "linhas;", sum(1 for r in body if r[8] not in ("", "0")), "em uso; atualizadas:", ", ".join(sorted(set(updated))))
