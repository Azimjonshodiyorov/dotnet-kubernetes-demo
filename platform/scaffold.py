"""Preview/apply a small feature skeleton derived from the existing School reference."""
from pathlib import Path
import re

REFERENCE = (
    "src/{prefix}.Domain/Schools/School.cs",
    "src/{prefix}.Application/Features/Schools/CreateSchool.cs",
    "src/{prefix}.Application/Features/Schools/CreateSchoolValidator.cs",
    "tests/{prefix}.UnitTests/Schools/SchoolTests.cs",
)

def preview(root, entity, plural):
    for name in (entity, plural):
        if not re.fullmatch(r"[A-Z][A-Za-z0-9]{0,49}", name):
            raise ValueError("Explicit PascalCase singular and plural required.")
    if entity == "School" or plural == "Schools":
        raise ValueError("Choose a new entity and feature name.")
    root = Path(root).resolve()
    domains = list((root / "src").glob("*.Domain/Schools/School.cs"))
    if len(domains) != 1:
        raise ValueError("Expected exactly one verified School reference.")
    prefix = domains[0].parent.parent.name.removesuffix(".Domain")
    def replace(text):
        return re.sub(r"Schools|School|schools|school", lambda m: {
            "Schools": plural, "School": entity,
            "schools": plural[0].lower()+plural[1:], "school": entity[0].lower()+entity[1:]
        }[m.group()], text)
    result = {}
    for pattern in REFERENCE:
        rel = pattern.format(prefix=prefix)
        source = root / rel
        target = root / replace(rel)
        if not source.is_file() or not source.resolve().is_relative_to(root):
            raise ValueError("Reference missing or outside project: " + rel)
        if not target.resolve().is_relative_to(root) or target.exists():
            raise ValueError("Target exists or is outside project: " + str(target))
        result[target] = replace(source.read_text(encoding="utf-8"))
    return result

def apply(files):
    # All paths preflighted; exclusive writes prevent accidental overwrites.
    created = []
    try:
        for path, content in files.items():
            path.parent.mkdir(parents=True, exist_ok=True)
            with path.open("x", encoding="utf-8") as handle:
                created.append(path)
                handle.write(content)
    except OSError:
        for path in created:
            path.unlink(missing_ok=True)
        raise
