"""Compara as amostras horárias com os blocos das agendas da ilha."""

import argparse
from collections import Counter
import json
from pathlib import Path


def minutes(value):
    hour, minute = map(int, value.split(":"))
    return 60 * hour + minute


def main():
    root = Path(__file__).resolve().parents[4]
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", type=Path)
    args = parser.parse_args()
    data = root / "Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration"
    agendas = {}
    for path in sorted(data.glob("*.json")):
        agenda = json.loads(path.read_text())
        agendas[agenda["npcId"]] = agenda["entries"]

    report = json.loads(args.report.read_text())
    counts = Counter()
    differences = []
    for sample in report["hourly_samples"]:
        hour = sample["clock_hour"]
        minute = hour * 60 % 1440
        for row in sample["characters"]:
            npc = row["id"]
            if npc == "bento":
                counts["rotina_independente"] += 1
                continue
            matching = [entry for entry in agendas[npc]
                        if minutes(entry["start"]) <= minute < minutes(entry["end"])]
            if len(matching) != 1:
                raise ValueError(f"{npc} às {hour}: {len(matching)} blocos de agenda")
            entry = matching[0]
            expected = (entry["activityId"], entry.get("targetId"))
            observed = (row["activity"] or None,
                        row.get("observed_target", row.get("expected_destination")) or None)
            if expected == observed:
                counts["corresponde"] += 1
                continue
            counts["diverge"] += 1
            differences.append({"clock_hour": hour, "npc": npc, "entry": entry["id"],
                                "scheduled": expected, "observed": observed})

    print(json.dumps({"counts": counts, "differences": differences},
                     ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
