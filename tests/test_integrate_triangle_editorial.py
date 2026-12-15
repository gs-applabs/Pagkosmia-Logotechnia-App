import copy
import unittest
from pathlib import Path
from tools.integrate_triangle_editorial import apply_book, load_plan, text_hash

class TriangleEditorialTests(unittest.TestCase):
    def setUp(self):
        self.book = {"title": "test", "blocks": [
            {"id": "p1", "fr": "original", "el": "old", "kind": "paragraph", "notes": ["keep"]},
            {"id": "art", "kind": "figure", "asset": "keep.webp"},
            {"id": "p2", "fr": "last", "el": "unchanged"},
        ]}
        self.plan = {
            "p1": (text_hash("original"), text_hash("old"), text_hash("new"), "new"),
            "p2": (text_hash("last"), text_hash("unchanged"), text_hash("unchanged"), "unchanged"),
        }

    def test_exact_merge_and_idempotence(self):
        expected = copy.deepcopy(self.book)
        expected["blocks"][0]["el"] = "new"
        self.assertEqual(apply_book(self.book, self.plan), 1)
        self.assertEqual(self.book, expected)
        self.assertEqual(apply_book(self.book, self.plan), 0)
        self.assertEqual(apply_book(self.book, self.plan, True), 0)

    def test_changed_canonical_greek_is_not_overwritten(self):
        self.book["blocks"][2]["el"] = "newer canonical translation"
        before = copy.deepcopy(self.book)
        with self.assertRaisesRegex(ValueError, "p2"):
            apply_book(self.book, self.plan)
        self.assertEqual(self.book, before)

    def test_changed_original_and_missing_id_fail(self):
        self.book["blocks"][0]["fr"] = "different"
        with self.assertRaisesRegex(ValueError, "p1"):
            apply_book(self.book, self.plan)
        self.book["blocks"].pop()
        with self.assertRaisesRegex(ValueError, "ID set"):
            apply_book(self.book, self.plan)

    def test_verify_only_rejects_unapplied_proposal(self):
        with self.assertRaisesRegex(ValueError, "p1"):
            apply_book(self.book, self.plan, True)

    def test_real_repository_audit_loads(self):
        plan = load_plan(Path(__file__).resolve().parents[1])
        self.assertEqual(len(plan), 3580)
        self.assertEqual(sum(old != new for _, old, new, _ in plan.values()), 741)
