"""Deterministic capability planner. Never provisions infrastructure."""
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CATALOG = json.loads((Path(__file__).with_name("blueprint.json")).read_text(encoding="utf-8"))

def resolve(name, kind, profile, include=(), exclude=(), *, use_preset=True):
    if not isinstance(name, str) or not re.fullmatch(r"[A-Z][A-Za-z0-9]{0,49}", name):
        raise ValueError("Use a PascalCase project name (1-50 characters).")
    if kind not in CATALOG["presets"] or profile not in CATALOG["profiles"]:
        raise ValueError("Unknown project type or architecture profile.")
    modules = CATALOG["modules"]
    include, exclude = set(include), set(exclude)
    unknown = (include | exclude) - modules.keys()
    if unknown:
        raise ValueError("Unknown modules: " + ", ".join(sorted(unknown)))
    requested = (set(CATALOG["presets"][kind]) if use_preset else set()) | include
    if profile != "starter":
        requested.add("monitoring")
    if include & exclude:
        raise ValueError("A module cannot be both included and excluded.")
    requested -= exclude
    resolved, visiting = [], set()
    def visit(key):
        if key in exclude:
            raise ValueError("Required dependency excluded: " + key)
        if key in visiting:
            raise ValueError("Cyclic dependency: " + key)
        if key in resolved:
            return
        if key not in modules:
            raise ValueError("Missing dependency: " + key)
        visiting.add(key)
        for dependency in sorted(modules[key]["requires"]):
            visit(dependency)
        visiting.remove(key)
        resolved.append(key)
    for key in sorted(requested):
        visit(key)
    selected = [{"id": key, **modules[key]} for key in resolved]
    overlays = ["docker-compose.yml"] + sorted({m["overlay"] for m in selected if "overlay" in m})
    stack = list(dict.fromkeys(CATALOG["profiles"][profile] + [t for m in selected for t in m["stack"]]))
    planned = [m["id"] for m in selected if m["status"] == "planned"]
    return {"schema": 2, "name": name, "kind": kind, "profile": profile,
            "include": sorted(include), "exclude": sorted(exclude), "use_preset": use_preset,
            "modules": selected, "technology_candidates": stack, "compose_files": overlays,
            "planned_modules": planned, "local_generation_allowed": not planned,
            "deployment_ready": False,
            "notice": "Existing template retains all baseline services. Selection enables existing optional overlays; planned modules are not generated. Profile is an architecture target, not provisioned capacity."}

def validate(raw):
    if not isinstance(raw, dict) or raw.get("schema") != 2:
        raise ValueError("Expected blueprint schema 2.")
    for key in ("include", "exclude"):
        if not isinstance(raw.get(key), list) or not all(isinstance(x, str) for x in raw[key]):
            raise ValueError("Invalid module list: " + key)
    if type(raw.get("use_preset")) is not bool:
        raise ValueError("Invalid use_preset.")
    # Never trust paths, commands, or deployment claims from imported plans.
    return resolve(raw["name"], raw["kind"], raw["profile"], raw["include"],
                   raw["exclude"], use_preset=raw["use_preset"])

def write_blueprint(path, value):
    with Path(path).open("x", encoding="utf-8") as handle:
        json.dump(value, handle, indent=2, ensure_ascii=False)
        handle.write("\n")

def generate(raw, destination, *, allow_planned=False, runner=subprocess.run):
    result = validate(raw)
    if result["planned_modules"] and not allow_planned:
        raise ValueError("Not implemented: " + ", ".join(result["planned_modules"]) +
                         ". Use --allow-planned only for a baseline scaffold.")
    target = Path(destination).resolve()
    if target.exists() or target == ROOT or ROOT in target.parents:
        raise ValueError("Choose a new output directory outside the source repository.")
    if not target.parent.is_dir():
        raise ValueError("Output parent directory must already exist.")
    # Stage locally, publish only after generation succeeds. Never remove existing user directories.
    with tempfile.TemporaryDirectory(prefix=".blueprint-", dir=target.parent) as stage:
        work = Path(stage) / "solution"
        runner(["dotnet", "new", "install", str(ROOT)], check=True, cwd=ROOT)
        runner(["dotnet", "new", "school-cloud", "-n", result["name"], "-o", str(work)], check=True, cwd=ROOT)
        for relative in result["compose_files"]:
            if not (work / relative).is_file():
                raise ValueError("Template missing required Compose file: " + relative)
        write_blueprint(work / "enterprise-blueprint.json", result)
        command = "docker compose " + " ".join("-f " + p for p in result["compose_files"])
        (work / "BLUEPRINT.md").write_text(
            "# Generated architecture blueprint\n\n" + result["notice"] +
            "\n\nCopy .env.example to .env and set local secrets. From the generated root:\n\n"
            + command + " config --quiet\n\n" + command + " up --build -d\n\n"
            + "Run build, tests, restore drills and security checks before production. "
            + "Planned modules: " + (", ".join(result["planned_modules"]) or "none") + "\n",
            encoding="utf-8")
        # Reserve the destination exclusively; move only files created in our staging directory.
        target.mkdir()
        try:
            for child in work.iterdir():
                shutil.move(str(child), str(target / child.name))
        except OSError:
            # Retain the partial directory for inspection rather than deleting unknown data.
            raise
    return result
