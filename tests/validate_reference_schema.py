"""Run the published P2B schema against SQLite independently of the P2A placeholder."""
from pathlib import Path
import json
import re
import sqlite3
import unittest


ROOT = Path(__file__).resolve().parents[1]
NOTE = (ROOT / "Docs" / "database_schema.md").read_text(encoding="utf-8-sig")
[DDL] = re.findall(r"^```sql\n(.*?)^```", NOTE, re.MULTILINE | re.DOTALL)
LIMIT_CENTS = 9_999_999_999_999
REFERENCE_INDEXES = {
    "UX_Invoices_InvoiceNumber": ("Invoices", 1, ["InvoiceNumber"]),
    "IX_Projects_ClientId": ("Projects", 0, ["ClientId"]),
    "IX_Projects_Status_DueDate": ("Projects", 0, ["Status", "DueDate"]),
    "IX_Deliverables_ProjectId": ("Deliverables", 0, ["ProjectId"]),
    "IX_Invoices_ClientId": ("Invoices", 0, ["ClientId"]),
    "IX_Invoices_Status_DueDate": ("Invoices", 0, ["Status", "DueDate"]),
    "IX_Payments_InvoiceId": ("Payments", 0, ["InvoiceId"]),
}


class ReferenceSchemaTests(unittest.TestCase):
    def setUp(self):
        self.db = sqlite3.connect(":memory:")
        self.addCleanup(self.db.close)
        self.db.execute("PRAGMA foreign_keys = ON")
        self.db.executescript(DDL)
        self.db.execute("INSERT INTO Clients (FullName, CreatedAt) VALUES ('Test Client', '2026-01-01')")

    def invoice(self, number, cents, status="Draft", snapshot=None):
        return self.db.execute(
            """INSERT INTO Invoices
               (ClientId, InvoiceNumber, IssueDate, DueDate, TotalAmount, Status, IssuedPresentationJson, CurrencySymbol)
               SELECT 1, ?, '2026-01-01', '2026-01-31', ?, ?, ?, CurrencySymbol FROM StudioProfile WHERE Id=1""",
            (number, cents, status, snapshot),
        ).lastrowid

    def test_schema_and_complete_index_signatures(self):
        self.db.executescript(DDL)
        tables = {r[0] for r in self.db.execute(
            "SELECT name FROM sqlite_schema WHERE type='table' AND name NOT LIKE 'sqlite_%'")}
        self.assertEqual(tables, {"StudioProfile", "Clients", "Projects", "Deliverables", "Invoices",
                                  "InvoiceItems", "Payments", "SchemaMigrations"})
        self.assert_reference_indexes()
        self.assertEqual(self.db.execute("PRAGMA user_version").fetchone(), (0,))
        self.assertEqual(self.db.execute("SELECT count(*) FROM StudioProfile").fetchone(), (1,))

    def assert_reference_indexes(self):
        found = {}
        tables = self.db.execute("SELECT name FROM sqlite_schema WHERE type='table' AND name NOT LIKE 'sqlite_%'")
        for (table,) in tables:
            for _, name, unique, origin, partial in self.db.execute("SELECT * FROM pragma_index_list(?)", (table,)):
                if origin == "c":
                    self.assertFalse(partial, name)
                    keys = self.db.execute(
                        'SELECT name, "desc", coll FROM pragma_index_xinfo(?) WHERE key ORDER BY seqno',
                        (name,),
                    ).fetchall()
                    for _, descending, collation in keys:
                        self.assertEqual((descending, collation), (0, "BINARY"), name)
                    found[name] = (table, unique, [column for column, _, _ in keys])
        self.assertEqual(found, REFERENCE_INDEXES)

    def test_index_gate_rejects_missing_or_redefined_unique_index(self):
        self.db.execute("DROP INDEX UX_Invoices_InvoiceNumber")
        self.assertEqual(self.db.execute("PRAGMA integrity_check").fetchone(), ("ok",))
        self.assertEqual(self.db.execute("PRAGMA foreign_key_check").fetchall(), [])
        with self.assertRaises(AssertionError):
            self.assert_reference_indexes()
        for key in ("IssueDate", "InvoiceNumber COLLATE NOCASE", "InvoiceNumber DESC"):
            with self.subTest(key=key):
                self.db.execute(f"CREATE UNIQUE INDEX UX_Invoices_InvoiceNumber ON Invoices({key})")
                with self.assertRaises(AssertionError):
                    self.assert_reference_indexes()
                self.db.execute("DROP INDEX UX_Invoices_InvoiceNumber")

    def test_integer_cents_and_full_payment(self):
        for amount in (1, LIMIT_CENTS):
            invoice_id = self.invoice(str(amount), amount, "Unpaid", json.dumps({"studioName": "Test Studio"}))
            self.db.execute("""INSERT INTO Payments (InvoiceId, AmountPaid, PaymentDate, PaymentMethod)
                               VALUES (?, ?, '2026-01-01', 'Cash')""", (invoice_id, amount))
            self.assertEqual(self.db.execute(
                "SELECT typeof(TotalAmount), TotalAmount, AmountPaid FROM Invoices JOIN Payments ON InvoiceId=Invoices.Id WHERE Invoices.Id=?",
                (invoice_id,)).fetchone(), ("integer", amount, amount))
        for invalid in (-1, 0.5, LIMIT_CENTS + 1):
            with self.subTest(invalid=invalid), self.assertRaises(sqlite3.IntegrityError):
                self.invoice("invalid", invalid)
        for invalid in (0, 0.5, LIMIT_CENTS + 1):
            with self.subTest(invalid=invalid), self.assertRaises(sqlite3.IntegrityError):
                self.db.execute("""INSERT INTO Payments (InvoiceId, AmountPaid, PaymentDate, PaymentMethod)
                                   VALUES (1, ?, '2026-01-01', 'Cash')""", (invalid,))

    def test_invoice_numbers_are_unique_and_drafts_capture_presentation_on_issue(self):
        invoice_id = self.invoice("INV-2026-001", 1)
        with self.assertRaises(sqlite3.IntegrityError):
            self.invoice("INV-2026-001", 1)
        for invalid_snapshot in (None, "broken JSON", "42"):
            with self.subTest(snapshot=invalid_snapshot), self.assertRaises(sqlite3.IntegrityError):
                self.db.execute("UPDATE Invoices SET Status='Unpaid', IssuedPresentationJson=? WHERE Id=?",
                                (invalid_snapshot, invoice_id))
        self.db.execute("UPDATE Invoices SET Status='Unpaid', IssuedPresentationJson=? WHERE Id=?",
                        (json.dumps({"studioName": "Studio at issue"}), invoice_id))
        with self.assertRaises(sqlite3.IntegrityError):
            self.db.execute("UPDATE Invoices SET IssuedPresentationJson=NULL WHERE Id=?", (invoice_id,))

    def test_project_locks_currency_after_project_deletion(self):
        self.db.execute("UPDATE StudioProfile SET CurrencySymbol='USD'")
        self.db.execute("INSERT INTO Projects (ClientId, Title, CreatedAt) VALUES (1, 'Test project', '2026-01-01')")
        self.db.execute("DELETE FROM Projects")
        for statement in ["UPDATE StudioProfile SET CurrencyLocked=0", "UPDATE StudioProfile SET CurrencySymbol='EUR'"]:
            with self.assertRaises(sqlite3.IntegrityError):
                self.db.execute(statement)

    def test_issued_presentation_survives_profile_edits(self):
        with self.assertRaises(sqlite3.IntegrityError):
            self.invoice("missing", 1, "Unpaid")
        snapshot = json.dumps({"studioName": "Old Studio", "paymentInstructions": "Original instructions"})
        invoice_id = self.invoice("INV-2026-001", 1, "Unpaid", snapshot)
        self.db.execute("UPDATE StudioProfile SET StudioName='New Studio', PaymentInstructions='Changed'")
        with self.assertRaises(sqlite3.IntegrityError):
            self.db.execute("UPDATE Invoices SET IssuedPresentationJson='{}' WHERE Id=?", (invoice_id,))
        with self.assertRaises(sqlite3.IntegrityError):
            self.db.execute("UPDATE StudioProfile SET CurrencySymbol='EUR'")
        self.assertEqual(self.db.execute("SELECT IssuedPresentationJson FROM Invoices WHERE Id=?", (invoice_id,)).fetchone(), (snapshot,))

    def test_performance_fixture_has_1000_operational_rows(self):
        # Use a dedicated empty workspace because setUp already inserted a test client.
        db = sqlite3.connect(":memory:")
        self.addCleanup(db.close)
        db.execute("PRAGMA foreign_keys=ON")
        db.executescript(DDL)
        db.executescript((ROOT / "tests" / "fixtures" / "benchmark.sql").read_text(encoding="utf-8"))
        expected = {"Clients": 100, "Projects": 200, "Deliverables": 300, "Invoices": 150,
                    "InvoiceItems": 150, "Payments": 100}
        for table, count in expected.items():
            self.assertEqual(db.execute(f"SELECT count(*) FROM {table}").fetchone(), (count,))
        self.assertEqual(db.execute("PRAGMA foreign_key_check").fetchall(), [])


if __name__ == "__main__":
    unittest.main()
