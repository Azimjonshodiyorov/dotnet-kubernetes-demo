"""Local-only planning and existing .NET template wrapper; no provisioning."""
import argparse
import json
import math
from pathlib import Path
import re
import subprocess
from scaffold import preview, apply
from blueprint import CATALOG as BLUEPRINT, resolve, generate, write_blueprint

ROOT = Path(__file__).resolve().parents[1]
CATALOG = json.loads((ROOT / "platform/catalog.json").read_text(encoding="utf-8"))
TECH = {t["name"]: t for t in CATALOG["technologies"]}

def capacity(users, dau, requests, peak, pod_rps, utilization):
    values = (users, dau, requests, peak, pod_rps, utilization)
    if not all(math.isfinite(x) and x > 0 for x in values) or dau > 100 or utilization > 100:
        raise ValueError("Positive finite inputs; percentages <=100.")
    daily = users * dau / 100 * requests
    avg = daily / 86400
    high = avg * peak
    return {"daily_requests": daily, "average_rps": avg, "peak_rps": high,
            "illustrative_pods": math.ceil(high / (pod_rps * utilization / 100))}

def plan(name, features):
    if not re.fullmatch(r"[A-Z][A-Za-z0-9]{0,49}", name):
        raise ValueError("Use a PascalCase project name, max 50 characters.")
    unknown = set(features) - TECH.keys()
    if unknown:
        raise ValueError("Unknown features: " + ", ".join(sorted(unknown)))
    return {"schema": 1, "name": name, "core": [".NET", "Angular", "PostgreSQL"],
            "features": [TECH[n] for n in dict.fromkeys(features)],
            "notice": "Feature selection is a plan, not installed integrations."}

def write_new(path, value):
    with path.open("x", encoding="utf-8") as f:
        json.dump(value, f, ensure_ascii=False, indent=2)
        f.write("\n")

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    subs = parser.add_subparsers(dest="command", required=True)
    ls = subs.add_parser("list")
    ls.add_argument("--group", choices=[g["id"] for g in CATALOG["groups"]])
    cap = subs.add_parser("capacity")
    for name, default in [("users", 100_000_000), ("dau", 20), ("requests", 30), ("peak", 8),
                          ("pod-rps", 250), ("utilization", 65)]:
        cap.add_argument("--"+name, type=float, default=default)
    pl = subs.add_parser("plan")
    pl.add_argument("--name", required=True)
    pl.add_argument("--features", default="")
    pl.add_argument("--out", type=Path, required=True)
    new = subs.add_parser("new")
    new.add_argument("--plan", type=Path, required=True)
    new.add_argument("--out", type=Path, required=True)
    bp = subs.add_parser("blueprint")
    bp.add_argument("--name", required=True)
    bp.add_argument("--kind", choices=BLUEPRINT["presets"], required=True)
    bp.add_argument("--profile", choices=BLUEPRINT["profiles"], default="starter")
    bp.add_argument("--include", default="")
    bp.add_argument("--exclude", default="")
    bp.add_argument("--no-preset", action="store_true")
    bp.add_argument("--out", type=Path, required=True)
    build = subs.add_parser("build")
    build.add_argument("--plan", type=Path, required=True)
    build.add_argument("--out", type=Path, required=True)
    build.add_argument("--allow-planned", action="store_true")
    module = subs.add_parser("module")
    module.add_argument("--entity", required=True)
    module.add_argument("--plural", required=True)
    module.add_argument("--project", type=Path, default=ROOT)
    module.add_argument("--apply", action="store_true")
    args = parser.parse_args()
    try:
        if args.command == "list":
            result = [t for t in TECH.values() if not args.group or t["group"] == args.group]
        elif args.command == "capacity":
            result = capacity(args.users, args.dau, args.requests, args.peak, args.pod_rps, args.utilization)
        elif args.command == "plan":
            result = plan(args.name, [x.strip() for x in args.features.split(",") if x.strip()])
            write_new(args.out, result)
        elif args.command == "blueprint":
            split = lambda value: [x.strip() for x in value.split(",") if x.strip()]
            result = resolve(args.name, args.kind, args.profile, split(args.include),
                             split(args.exclude), use_preset=not args.no_preset)
            write_blueprint(args.out, result)
        elif args.command == "build":
            result = generate(json.loads(args.plan.read_text(encoding="utf-8")), args.out,
                              allow_planned=args.allow_planned)
        elif args.command == "module":
            files = preview(args.project, args.entity, args.plural)
            if args.apply:
                apply(files)
            result = {"applied": args.apply, "files": {str(p): c for p, c in files.items()},
                      "notice": "Domain, command, validator and tests only. Review business fields and add persistence/API explicitly."}
        else:
            raw = json.loads(args.plan.read_text(encoding="utf-8"))
            result = plan(raw["name"], [t["name"] for t in raw["features"]])
            target = args.out.resolve()
            if target.exists() or target == ROOT or ROOT in target.parents:
                raise ValueError("Choose a new output directory outside the source repository.")
            subprocess.run(["dotnet", "new", "install", str(ROOT)], check=True, cwd=ROOT)
            subprocess.run(["dotnet", "new", "school-cloud", "-n", result["name"], "-o", str(target)], check=True, cwd=ROOT)
            write_new(target / "enterprise-plan.json", result)
        print(json.dumps(result, ensure_ascii=False, indent=2))
    except (ValueError, OSError, KeyError, TypeError, subprocess.CalledProcessError) as error:
        parser.exit(1, str(error) + "\n")

if __name__ == "__main__":
    main()
