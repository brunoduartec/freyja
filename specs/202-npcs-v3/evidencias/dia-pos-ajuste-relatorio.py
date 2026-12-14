import csv
from collections import Counter, defaultdict
import json
import math
from pathlib import Path
import sys

root = Path(sys.argv[1])
evidence = Path(sys.argv[2])
agenda_dir = Path("Freyja/Assets/_Project/NpcScheduling/Data/npcs/world_integration")

def read_tsv(path):
    with path.open(newline="") as source:
        return list(csv.DictReader(source, delimiter="\t"))

def clock_minutes(value):
    hour, minute = value.split(":")
    return 60 * int(hour) + int(minute)

agendas = {}
for path in agenda_dir.glob("*.json"):
    agenda = json.loads(path.read_text())
    agendas[agenda["npcId"]] = agenda["entries"]

samples = read_tsv(root / "samples.tsv")
events = read_tsv(root / "events.tsv")
frames = defaultdict(list)
for row in samples:
    frames[row["real"]].append(row)

summary = {}
first_clock = float(samples[0]["clock"])
previous_clock = first_clock
cycles = 0
first_whole_hour = math.ceil(first_clock)
for rows in frames.values():
    now = float(rows[0]["clock"])
    if now < previous_clock - 12:
        cycles += 1
    previous_clock = now
    hour = math.floor(now) + cycles * 24
    if not first_whole_hour <= hour < first_whole_hour + 24 or hour in summary:
        continue
    characters = []
    for row in sorted(rows, key=lambda row: row["npc"]):
        npc = row["npc"]
        minute = now * 60
        scheduled = (next(entry for entry in agendas[npc]
                          if clock_minutes(entry["start"]) <= minute < clock_minutes(entry["end"]))
                     if npc in agendas else {})
        characters.append({
            "id": npc,
            "position": [float(row[axis]) for axis in ("x", "y", "z")],
            "activity": row["activity"] or None,
            "expected_activity": scheduled.get("activityId"),
            "expected_destination": scheduled.get("targetId"),
            "observed_target": row["target"] or None,
            "activity_state": row["activityState"],
            "walker": row["move"],
            "bento_agenda_reason": "rotina_independente" if npc == "bento" else None,
        })
    assert len(characters) == 16, rows[0]
    summary[hour] = {"elapsed_hours": float(rows[0]["gameHours"]), "clock_hour": now, "characters": characters}

assert len(summary) == 24, summary.keys()
failures = [event for event in events if event["kind"] == "ActivityFailed"]
motion = (root / "motion.tsv").read_text().splitlines()
overlap_header = motion.index("npc\tnpc\tmax_capsule_overlap_frames")
movement = {}
for line in motion[1:overlap_header]:
    npc, stall, drop, offnav = line.split("\t")
    movement[npc] = {"max_stationary_seconds": float(stall), "max_y_drop_per_frame": float(drop),
                     "off_navmesh_frames": int(offnav)}
overlaps = []
for line in motion[overlap_header + 1:-1]:
    first, second, count = line.split("\t")
    overlaps.append({"npc": first, "other_npc": second, "max_overlap_frames": int(count)})
completion = dict(token.split("=") for token in (root / "completed.txt").read_text().split())

anchors = {}
stationary_series = {}
for row in samples:
    npc = row["npc"]
    if row["move"] != "Running" or row["agent"] != "True" or row["visible"] in ("0", "unknown"):
        anchors.pop(npc, None)
        continue
    position = tuple(float(row[axis]) for axis in ("x", "y", "z"))
    sample_time = float(row["real"])
    anchor_position, anchor_time = anchors.setdefault(npc, (position, sample_time))
    if math.dist(position, anchor_position) >= 0.03:
        anchors[npc] = (position, sample_time)
        continue
    duration = round(sample_time - anchor_time, 2)
    if duration < 10:
        continue
    stationary_series[(npc, anchor_time)] = {
        "npc": npc,
        "position": list(anchor_position),
        "start_real_seconds": anchor_time,
        "last_real_seconds": sample_time,
        "duration_real_seconds": duration,
    }

report = {
    "version": "6000.3.25f1",
    "scene": "Assets/_Project/Scenes/Ilha_Principal.unity",
    "date": "2026-12-13",
    "environment": "Editor isolado em batchmode, cópia da cena e do código de gameplay da branch 202-npcs-v3",
    "timeScale": 10,
    "cycleSeconds": 3600,
    "start_clock": first_clock,
    "elapsed_game_hours": float(completion["hours"]),
    "duration_real_seconds": float(completion["real"]),
    "last_raw_sample_elapsed_game_hours": float(samples[-1]["gameHours"]),
    "stationary_detection_method": "Por frame, mede a parada dentro de cada operação e exclui o trecho invisível da mina. A série de amostras a cada 0,5 s identifica bloqueios no mesmo lugar que atravessam falhas, fallbacks e novos deslocamentos entre amostras. Limiar de deslocamento de 0,03 m.",
    "collision_and_fall_monitoring": "Desnível negativo por frame e sobreposição horizontal aproximada entre cápsulas com centro no Transform, diferença de altura abaixo de 0,3 m e pelo menos um agente ativo. O desnível máximo de Joaquim inclui o reposicionamento da passagem pela mina. São sinais diagnósticos, sem identificar causa, colisão com cenário, velocidade vertical, eventos entre frames ou rotinas de Bento.",
    "visual_observation": "O ensaio batch não realizou inspeção pela câmera de jogo.",
    "editor_update_frames": int(motion[-1].split("=")[1]),
    "moving_off_navmesh_frames": sum(row["off_navmesh_frames"] for row in movement.values()),
    "movement_by_npc": movement,
    "stationary_series_over_10_seconds": list(stationary_series.values()),
    "capsule_overlap_observations": overlaps,
    "joaquim_hidden_samples": sum(row["npc"] == "world_joaquim_neves" and row["visible"] == "0" for row in samples),
    "failure_counts_by_reason": dict(Counter(row["reason"] for row in failures)),
    "failure_counts_by_npc": dict(Counter(row["npc"] for row in failures)),
    "activity_failures": failures,
    "all_events": events,
    "hourly_samples": list(summary.values()),
    "result": "falhas_de_atividade_ainda_presentes" if failures else "inspecao_visual_pendente",
}
(evidence / "dia-pos-ajuste.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n")
