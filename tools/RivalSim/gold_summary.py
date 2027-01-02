#!/usr/bin/env python3
"""Summarises the output of tools/RivalSim for the gold economy (card "payout by district").

Usage: python3 tools/RivalSim/gold_summary.py OUTPUT.txt [OUTPUT2.txt ...]
Produce the output with, for example:
  dotnet run --project tools/RivalSim -c Release -- --seed-range 1-10 --days 365 --player bot > out.txt

Reports, over every game in the file: the average final gold of the rivals and of the player, the characters kept, the characters dropped
for lack of wage gold, and the rivals eliminated (with the day, so an elimination in the first month shows as "at once").
"""
import re
import sys

LINE = re.compile(r"^\s+(?P<name>.+?)\s+goal=(?P<goal>\S+)\s+daysAlive=\s*(?P<days>\d+).*?hired=(?P<hired>\d+) droppedForWages=(?P<dropped>\d+) "
                  r"gold=(?P<gold>-?\d+) chars=(?P<chars>\d+) holdings=(?P<holdings>\d+) districts=(?P<districts>\d+) infamy=(?P<infamy>\d+)(?P<rest>.*)$")


def summarise(path):
    rivals, players, seed, early = [], [], None, []
    with open(path, encoding="utf-8") as f:
        for raw in f:
            m = re.match(r"=== seed (\d+)", raw)
            if m:
                seed = int(m.group(1))
                continue
            m = LINE.match(raw.rstrip("\n"))
            if not m:
                continue
            row = {k: (int(v) if v.lstrip("-").isdigit() else v) for k, v in m.groupdict().items()}
            row["seed"] = seed
            row["eliminated"] = "ELIMINATED" in row["rest"]
            (players if row["goal"] == "(player)" else rivals).append(row)
            if row["goal"] != "(player)" and row["eliminated"] and row["days"] <= 35:
                early.append((seed, row["name"], row["days"]))

    def avg(rows, key):
        return sum(r[key] for r in rows) / len(rows) if rows else float("nan")

    print(f"== {path}")
    print(f"rivals: {len(rivals)} guild-games; average final gold {avg(rivals, 'gold'):.1f}; average characters {avg(rivals, 'chars'):.2f}; "
          f"dropped for wages {sum(r['dropped'] for r in rivals)}; hired {sum(r['hired'] for r in rivals)}; "
          f"eliminated {sum(r['eliminated'] for r in rivals)}; eliminated within 35 days (at once): {len(early)} {early}")
    print(f"player: {len(players)} games; average final gold {avg(players, 'gold'):.1f}; average characters {avg(players, 'chars'):.2f}; "
          f"dropped for wages {sum(r['dropped'] for r in players)}; hired {sum(r['hired'] for r in players)}; "
          f"eliminated {sum(r['eliminated'] for r in players)}; average days alive {avg(players, 'days'):.0f}")


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    for p in sys.argv[1:]:
        summarise(p)
