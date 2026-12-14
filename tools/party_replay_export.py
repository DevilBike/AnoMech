"""Export one pull's party presses and the local player's starting state as C# replay data.

Reads an ACT/IINACT network log and writes a C# file with:
  - every press of each named party member (no auto-attacks), timed from an anchor, by seat;
  - the local player's job gauge, recasts and own statuses at each of the given anchors.

Names map to seats on the command line, so no character name lands in the generated file.

Usage:
    python party_replay_export.py <log> <Action.csv> <out.cs> \
        --namespace AnoMech.Scenarios.Umad.FullRun --class UmadStaticReplayData \
        --pull-start 2026-12-12T15:37:13 --anchor 2026-12-12T15:44:21.024 --end 2026-12-12T15:51:30 \
        --seed P3Start=0 --seed P4Start=308.03 \
        --seat "Name One=MainTank" --seat "Name Two=OffTank" ... --player "Name Six"
"""

from __future__ import annotations

import argparse
import csv
from datetime import datetime

ROLES = ["MainTank", "OffTank", "RegenHealer", "ShieldHealer", "MeleeDpsA", "MeleeDpsB", "PhysRangedDps", "CasterDps"]
SKIP_ACTIONS = {7, 8}
# Charges a level-100 trait adds over the sheet's MaxCharges.
CHARGES_AT_CAP = {24380: 2, 24381: 2}


def ts(text: str) -> datetime:
    # Log stamps carry 7 fractional digits and a UTC offset; compare in the log's local time.
    stamp = text[:26] if len(text) > 26 and text[19] == "." else text[:19]
    return datetime.fromisoformat(stamp)


def load_actions(path: str) -> dict[int, dict[str, str]]:
    rows = list(csv.reader(open(path, encoding="utf-8")))
    header = rows[0]
    out = {}
    for row in rows[1:]:
        try:
            key = int(row[0])
        except ValueError:
            continue
        out[key] = dict(zip(header, row))
    return out


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("log")
    ap.add_argument("action_csv")
    ap.add_argument("out")
    ap.add_argument("--namespace", required=True)
    ap.add_argument("--class", dest="cls", required=True)
    ap.add_argument("--pull-start", required=True)
    ap.add_argument("--anchor", required=True)
    ap.add_argument("--end", required=True)
    ap.add_argument("--seed", action="append", default=[])
    ap.add_argument("--seat", action="append", default=[])
    ap.add_argument("--player", required=True)
    args = ap.parse_args()

    actions = load_actions(args.action_csv)
    seat_of = {}
    for item in args.seat:
        name, role = item.rsplit("=", 1)
        assert role in ROLES, role
        seat_of[name] = role
    pull_start, anchor, end = ts(args.pull_start), ts(args.anchor), ts(args.end)
    seeds = [(s.split("=")[0], float(s.split("=")[1])) for s in args.seed]

    ids = {}
    presses = []          # (t, role, action, target)
    seen_seq = set()
    player_uses = []      # (datetime, action)
    gauge = []            # (datetime, bytes)
    statuses = []         # (datetime, kind, status, duration, stacks)
    player_id = None

    with open(args.log, encoding="utf-8", errors="replace") as f:
        for line in f:
            p = line.rstrip("\n").split("|")
            if len(p) < 3 or not p[1][:4].isdigit():
                continue
            kind = p[0]
            if kind not in ("21", "22", "31", "26", "30", "03"):
                continue
            t = ts(p[1])
            if t < pull_start or t > end:
                continue
            if kind == "03" and p[3] in seat_of:
                ids[p[2]] = p[3]
                continue
            if kind in ("21", "22"):
                name = p[3]
                if name not in seat_of:
                    continue
                ids[p[2]] = name
                action = int(p[4], 16)
                if action in SKIP_ACTIONS:
                    continue
                seq = (p[2], p[44] if len(p) > 44 else p[1])
                if seq in seen_seq:
                    continue
                seen_seq.add(seq)
                if name == args.player:
                    player_id = p[2]
                    player_uses.append((t, action))
                if t < anchor:
                    continue
                target_id = p[6]
                if target_id == p[2] or target_id in ("", "E0000000"):
                    target = "Self"
                elif target_id.startswith("4"):
                    target = "Enemy"
                elif p[7] in seat_of:
                    target = seat_of[p[7]]
                else:
                    target = "Self"
                presses.append(((t - anchor).total_seconds(), seat_of[name], action, target))
            elif kind == "31" and player_id and p[2] == player_id:
                raw = b"".join(int(x or "0", 16).to_bytes(4, "little") for x in p[3:7])
                gauge.append((t, raw))
            elif kind in ("26", "30") and player_id and p[7] == player_id and p[5] == player_id:
                status = int(p[2], 16)
                duration = float(p[4] or 0)
                stacks = int(p[9], 16) if len(p) > 9 and p[9] else 0
                statuses.append((t, kind, status, duration, stacks))

    lines = [
        "// <auto-generated>",
        "//   Produced by tools/party_replay_export.py; re-run it against another pull to refresh.",
        "// </auto-generated>",
        "using AnoMech.Core.Game.Party;",
        "using AnoMech.Core.Game.Replay;",
        "",
        f"namespace {args.namespace};",
        "",
        f"public static class {args.cls}",
        "{",
    ]

    for name, offset in seeds:
        at = anchor.timestamp() + offset
        raw = None
        for t, data in gauge:
            if t.timestamp() <= at:
                raw = data
        values = list(raw[2:16]) if raw else [0] * 14
        job = raw[0] if raw else 0
        groups = {}
        for t, action in player_uses:
            if t.timestamp() > at:
                break
            row = actions.get(action)
            if not row:
                continue
            recast = int(row["Recast100ms"]) / 10
            group = int(row["CooldownGroup"])
            if recast <= 2.5 or group in (0, 58):
                continue
            charges = CHARGES_AT_CAP.get(action, max(1, int(row["MaxCharges"])))
            full = groups.get(group, (0.0, recast, charges))[0]
            groups[group] = (max(full, t.timestamp()) + recast, recast, charges)
        recasts = []
        for group, (full, recast, charges) in sorted(groups.items()):
            remaining = full - at
            if remaining <= 0:
                continue
            total = recast * charges
            recasts.append((group - 1, total - remaining, total))
        active = {}
        for t, kind, status, duration, stacks in statuses:
            if t.timestamp() > at:
                break
            if kind == "26":
                active[status] = (t.timestamp(), duration, stacks)
            else:
                active.pop(status, None)
        own = []
        for status, (applied, duration, stacks) in sorted(active.items()):
            if duration >= 9999:
                own.append((status, 0.0, stacks))
                continue
            remaining = applied + duration - at
            if remaining > 0.2:
                own.append((status, remaining, stacks))
        # The gauge line is only sent on changes, so its Enshroud timer is stale; the status isn't.
        enshrouded = next((r for st, r, _ in own if st == 2593), None)
        if job == 39 and enshrouded is not None:
            ms = int(enshrouded * 1000)
            values[2], values[3] = ms & 0xFF, ms >> 8
        lines.append(f"    public static readonly RotationSeed {name} = new(")
        lines.append(f"        Job: {job},")
        lines.append(f"        Gauge: [{', '.join(str(v) for v in values)}],")
        lines.append("        Recasts: [" + ", ".join(f"new({g}, {e:.2f}f, {tot:.2f}f)" for g, e, tot in recasts) + "],")
        lines.append("        Statuses: [" + ", ".join(f"new({s}, {r:.2f}f, {k})" for s, r, k in own) + "]);")
        lines.append("")

    lines.append("    public static readonly PartyReplayPress[] Presses =")
    lines.append("    [")
    for t, role, action, target in sorted(presses):
        target_text = f"ReplayTarget.{target}" if target in ("Self", "Enemy") else f"ReplayTarget.Ally(PartyRole.{target})"
        lines.append(f"        new({t:.2f}f, PartyRole.{role}, {action}, {target_text}),")
    lines.append("    ];")
    lines.append("}")
    open(args.out, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
    print(f"{len(presses)} presses, seeds: {', '.join(n for n, _ in seeds)}")


if __name__ == "__main__":
    main()
