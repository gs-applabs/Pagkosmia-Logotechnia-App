import copy
import hashlib
import importlib.util
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

spec = importlib.util.spec_from_file_location(
    "distribution_evidence", Path(__file__).resolve().parents[1] / "tools/distribution_evidence.py")
m = importlib.util.module_from_spec(spec)
spec.loader.exec_module(m)


class DistributionEvidenceTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root = Path(self.temp.name)
        self.publish = self.root / "publish"
        self.publish.mkdir()
        self.deps = {
            "runtimeTarget": {"name": ".NETCoreApp,Version=v11.0/win-x64"},
            "targets": {".NETCoreApp,Version=v11.0/win-x64": {
                "PGK.Desktop.Wpf/1.5.0": {"dependencies": {"Microsoft.Web.WebView2": "1.0.2903.40"}},
                "Microsoft.Web.WebView2/1.0.2903.40": {},
                "runtimepack.Microsoft.NETCore.App.Runtime.win-x64/11.0.0": {},
            }},
            "libraries": {
                "PGK.Desktop.Wpf/1.5.0": {"type": "project"},
                "Microsoft.Web.WebView2/1.0.2903.40": {"type": "package"},
                "runtimepack.Microsoft.NETCore.App.Runtime.win-x64/11.0.0": {"type": "runtimepack"},
            },
        }
        payload = {
            "PGK.Desktop.Wpf.deps.json": json.dumps(self.deps).encode(),
            "PGK.Desktop.Wpf.runtimeconfig.json": b"{}",
            "PGK.Desktop.Wpf.exe": b"fixture application",
            "Opsis.UI.Wpf.dll": b"fixture DLL",
            "assets/intro/intro.webm": b"fixture intro",
            "Corpus/CI-FIXTURE.txt": b"fixture",
        }
        entries = []
        for name, content in payload.items():
            path = self.publish / name
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(content)
            entries.append({"path": name, "bytes": len(content), "sha256": hashlib.sha256(content).hexdigest()})
        self.receipt = {"scope": "synthetic isolated install QA", "applicationVersion": "1.5.0-alpha.16",
                        "source": "a" * 40, "algorithm": "SHA256", "files": len(entries),
                        "matched": len(entries), "bytes": sum(x["bytes"] for x in entries), "entries": entries}
        self.receipt_path = self.root / "installed.json"
        self.uninstall = self.root / "uninstall.json"
        m.write_json(self.uninstall, {"scope": self.receipt["scope"], "verified": True, "remainingFiles": 0})
        self.installer = self.root / "PGK-CI-Setup.exe"
        self.installer.write_bytes(b"fixture installer")
        self.output = self.root / "evidence"
        self.wpf = m.digest(self.publish / "Opsis.UI.Wpf.dll")
        self.intro = m.digest(self.publish / "assets/intro/intro.webm")

    def create(self):
        m.write_json(self.receipt_path, self.receipt)
        with patch.object(m, "WPF_HASH", self.wpf), patch.object(m, "INTRO_HASH", self.intro):
            return m.create_evidence(self.publish, self.receipt_path, self.uninstall,
                                     self.installer, "11.0.100-preview.1", "R376", self.output)

    def test_receipt_and_deterministic_bom(self):
        evidence = self.create()
        bom = m.read_json(self.output / "software-bom.cdx.json")
        self.assertEqual(evidence["sbom"]["components"], 3)
        self.assertEqual(bom["bomFormat"], "CycloneDX")
        self.assertEqual(bom["compositions"][0]["aggregate"], "incomplete")
        self.assertFalse(evidence["signed"])
        self.assertFalse(evidence["distributionAuthorized"])
        self.assertTrue(evidence["installer"]["testedExactArtifact"])
        self.assertEqual(evidence["sbom"]["sha256"], m.digest(self.output / "software-bom.cdx.json"))
        self.assertEqual(self.create(), evidence)

    def test_existing_wpf_reference_not_duplicated(self):
        deps = copy.deepcopy(self.deps)
        target = next(iter(deps["targets"].values()))
        target["Opsis.UI.Wpf/0.6.1.0"] = {}
        deps["libraries"]["Opsis.UI.Wpf/0.6.1.0"] = {"type": "reference"}
        bom = m.bom_from_deps(deps, "1.5.0-alpha.16", self.wpf)
        matches = [x for x in bom["components"] if x["name"] == "Opsis.UI.Wpf"]
        self.assertEqual(len(matches), 1)
        self.assertEqual(matches[0]["version"], "0.7.0")
        self.assertEqual(matches[0]["hashes"][0]["content"], self.wpf)

    def test_missing_dependency_rejected(self):
        deps = copy.deepcopy(self.deps)
        next(iter(deps["targets"].values()))["PGK.Desktop.Wpf/1.5.0"]["dependencies"]["missing"] = "1.0"
        with self.assertRaisesRegex(ValueError, "unresolved dependency"):
            m.bom_from_deps(deps, "1.5", self.wpf)

    def test_receipt_count_rejected(self):
        self.receipt["matched"] -= 1
        with self.assertRaisesRegex(ValueError, "incomplete"):
            self.create()

    def test_case_collision_rejected(self):
        self.receipt["entries"][1]["path"] = self.receipt["entries"][0]["path"].upper()
        with self.assertRaisesRegex(ValueError, "ambiguous"):
            self.create()

    def test_traversal_rejected(self):
        self.receipt["entries"][0]["path"] = "../outside"
        with self.assertRaisesRegex(ValueError, "unsafe"):
            self.create()

    def test_tampered_published_reference_rejected(self):
        (self.publish / "Opsis.UI.Wpf.dll").write_bytes(b"tampered DLL")
        with self.assertRaisesRegex(ValueError, "published bytes differ"):
            self.create()

    def test_uninstall_mismatch_rejected(self):
        m.write_json(self.uninstall, {"scope": self.receipt["scope"], "verified": True, "remainingFiles": 1})
        with self.assertRaisesRegex(ValueError, "uninstall"):
            self.create()

    def test_fixture_scope_mismatch_rejected(self):
        self.receipt["scope"] = "local installed payload QA"
        m.write_json(self.uninstall, {"scope": self.receipt["scope"], "verified": True, "remainingFiles": 0})
        with self.assertRaisesRegex(ValueError, "fixture marker"):
            self.create()


if __name__ == "__main__":
    unittest.main()
