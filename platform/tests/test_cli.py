import importlib.util
from pathlib import Path
import unittest
import sys
import tempfile
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from scaffold import preview, apply

spec = importlib.util.spec_from_file_location("platform_cli", Path(__file__).resolve().parents[1] / "cli.py")
cli = importlib.util.module_from_spec(spec)
spec.loader.exec_module(cli)

class PlatformTests(unittest.TestCase):
    def test_capacity(self):
        result = cli.capacity(100_000_000, 20, 30, 8, 250, 65)
        self.assertEqual(result["daily_requests"], 600_000_000)
        self.assertEqual(result["illustrative_pods"], 342)
    def test_invalid(self):
        for args in [(1, 101, 1, 1, 1, 1), (1, 1, 1, 1, 0, 1)]:
            with self.assertRaises(ValueError):
                cli.capacity(*args)
    def test_plan(self):
        self.assertEqual(len(cli.plan("Atlas", ["k6", "k6"])["features"]), 1)
        with self.assertRaises(ValueError):
            cli.plan("../Atlas", [])
        with self.assertRaises(ValueError):
            cli.plan("Atlas", ["Missing"])
    def test_scaffold(self):
        with tempfile.TemporaryDirectory() as temp:
            root = Path(temp)
            for reference in ("src/Demo.Domain/Schools/School.cs",
                              "src/Demo.Application/Features/Schools/CreateSchool.cs",
                              "src/Demo.Application/Features/Schools/CreateSchoolValidator.cs",
                              "tests/Demo.UnitTests/Schools/SchoolTests.cs"):
                path = root / reference
                path.parent.mkdir(parents=True, exist_ok=True)
                path.write_text("School Schools school schools", encoding="utf-8")
            result = preview(root, "Course", "Courses")
            self.assertEqual(len(result), 4)
            self.assertTrue(all(not p.exists() for p in result))
            self.assertTrue(all(c == "Course Courses course courses" for c in result.values()))
            apply(result)
            self.assertTrue(all(p.exists() for p in result))
            with self.assertRaises(ValueError):
                preview(root, "Course", "Courses")
    def test_catalog(self):
        self.assertEqual(len(cli.TECH), len(cli.CATALOG["technologies"]))
        self.assertTrue(all(t["url"].startswith("https://") for t in cli.TECH.values()))

if __name__ == "__main__":
    unittest.main()
