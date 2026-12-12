import importlib.util
from pathlib import Path
import unittest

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
    def test_catalog(self):
        self.assertEqual(len(cli.TECH), len(cli.CATALOG["technologies"]))
        self.assertTrue(all(t["url"].startswith("https://") for t in cli.TECH.values()))

if __name__ == "__main__":
    unittest.main()
