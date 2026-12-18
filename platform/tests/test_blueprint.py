import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from blueprint import CATALOG, resolve, validate, generate, write_blueprint

class BlueprintTests(unittest.TestCase):
    def test_erp_resolves_dependencies(self):
        plan = resolve("Atlas", "erp", "enterprise", ["storage"])
        ids = [x["id"] for x in plan["modules"]]
        self.assertLess(ids.index("identity"), ids.index("tenancy"))
        self.assertLess(ids.index("files"), ids.index("storage"))
        self.assertIn("docker/optional/keycloak.compose.yaml", plan["compose_files"])
        self.assertIn("docker/optional/storage.compose.yaml", plan["compose_files"])
        self.assertTrue(plan["local_generation_allowed"])
        self.assertFalse(plan["deployment_ready"])

    def test_all_presets(self):
        for kind in CATALOG["presets"]:
            for profile in CATALOG["profiles"]:
                plan = resolve("Atlas", kind, profile)
                self.assertEqual(plan, validate(plan))
                self.assertEqual(len(plan["technology_candidates"]), len(set(plan["technology_candidates"])))

    def test_planned_is_not_ready(self):
        plan = resolve("Atlas", "messenger", "hyperscale")
        self.assertIn("chat", plan["planned_modules"])
        self.assertFalse(plan["local_generation_allowed"])
        with tempfile.TemporaryDirectory() as parent:
            with self.assertRaisesRegex(ValueError, "Not implemented"):
                generate(plan, Path(parent) / "app")
            self.assertFalse((Path(parent) / "app").exists())

    def test_conflicts(self):
        for kwargs in ({"include": ["bogus"]}, {"exclude": ["identity"]},
                       {"include": ["files"], "exclude": ["files"]}):
            with self.assertRaises(ValueError):
                resolve("Atlas", "erp", "starter", **kwargs)

    def test_explicit_selection(self):
        plan = resolve("Atlas", "erp", "starter", ["storage"], use_preset=False)
        self.assertNotIn("workflow", [m["id"] for m in plan["modules"]])
        self.assertIn("identity", [m["id"] for m in plan["modules"]])

    def test_import_is_recomputed(self):
        plan = resolve("Atlas", "erp", "starter")
        plan["compose_files"] = ["../../secret"]
        plan["deployment_ready"] = True
        rebuilt = validate(plan)
        self.assertNotIn("../../secret", rebuilt["compose_files"])
        self.assertFalse(rebuilt["deployment_ready"])

    def test_generate_mocked_template(self):
        plan = resolve("Atlas", "erp", "enterprise", ["storage"])
        calls = []
        def runner(args, **kwargs):
            calls.append(args)
            if "-o" in args:
                root = Path(args[args.index("-o")+1])
                root.mkdir()
                for filename in plan["compose_files"]:
                    p = root / filename
                    p.parent.mkdir(parents=True, exist_ok=True)
                    p.write_text("services: {}", encoding="utf-8")
        with tempfile.TemporaryDirectory() as parent:
            target = Path(parent) / "app"
            generate(plan, target, runner=runner)
            self.assertEqual(json.loads((target/"enterprise-blueprint.json").read_text()), plan)
            self.assertIn("docker/optional/storage.compose.yaml", (target/"BLUEPRINT.md").read_text())
            self.assertEqual(len(calls), 2)
            with self.assertRaises(ValueError):
                generate(plan, target, runner=runner)

    def test_no_overwrite(self):
        with tempfile.TemporaryDirectory() as parent:
            path = Path(parent) / "plan.json"
            write_blueprint(path, {"a": 1})
            with self.assertRaises(FileExistsError):
                write_blueprint(path, {"a": 2})
            self.assertEqual(json.loads(path.read_text()), {"a": 1})

if __name__ == "__main__":
    unittest.main()
