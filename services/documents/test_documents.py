import os
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch
from io import BytesIO
import subprocess

from fastapi.testclient import TestClient
from moto import mock_aws
from openpyxl import load_workbook
from pypdf import PdfReader

from api import app, PART, Job
import storage
import worker
from reports import generate
from sign import sign, verify


class Documents(unittest.TestCase):
    def setUp(self):
        self.tmp = TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name)
        self.source = self.root / "source"
        self.source.write_bytes(Path("sample.csv").read_bytes())
        self.spec = Job(size=self.source.stat().st_size, mode="pdf").model_dump()

    def test_pdf_and_offline_signature(self):
        pdf = self.root / "report.pdf"
        generate(self.source, pdf, self.spec, "demo")
        self.assertIn("Chinoz", PdfReader(pdf).pages[0].extract_text())

        def openssl(*args):
            subprocess.run(
                ["openssl", *args], cwd=self.root, check=True, stderr=subprocess.PIPE
            )

        openssl(
            "req",
            "-x509",
            "-newkey",
            "rsa:2048",
            "-nodes",
            "-subj",
            "/CN=Local Test",
            "-keyout",
            "test.key",
            "-out",
            "test.pem",
            "-days",
            "1",
            "-addext",
            "keyUsage=digitalSignature,nonRepudiation",
        )
        openssl(
            "pkcs12",
            "-export",
            "-inkey",
            "test.key",
            "-in",
            "test.pem",
            "-out",
            "test.p12",
            "-passout",
            "pass:demo",
        )
        signed = self.root / "signed.pdf"
        sign(pdf, signed, self.root / "test.p12", b"demo")
        self.assertTrue(verify(signed, self.root / "test.pem"))
        self.assertFalse(verify(pdf, self.root / "test.pem"))

    def test_formula_is_text(self):
        self.source.write_text("Name\n=2+3\n")
        excel = self.root / "file.xlsx"
        generate(self.source, excel, self.spec, "test")
        self.assertEqual(load_workbook(excel).active["A2"].data_type, "s")
        self.source.with_suffix(".db").unlink()
        csv = self.root / "file.csv"
        generate(self.source, csv, self.spec, "test")
        self.assertIn("'=2+3", csv.read_text())

    @mock_aws
    @patch.dict(os.environ, {"DOCUMENT_TOKEN": "x" * 32})
    def test_pipeline(self):
        storage.s3.cache_clear()
        self.addCleanup(storage.s3.cache_clear)
        storage.s3().create_bucket(Bucket=storage.BUCKET)
        client = TestClient(app, headers={"x-token": "x" * 32, "x-owner": "a" * 64})
        self.assertEqual(
            client.post("/", json=self.spec, headers={"x-token": "bad"}).status_code,
            403,
        )
        self.assertEqual(
            client.post("/", json=dict(self.spec, size=PART * 5)).status_code, 413
        )
        self.assertEqual(
            client.post("/", json=dict(self.spec, sql="invalid")).status_code, 422
        )
        resp = client.post(
            "/",
            json=dict(
                self.spec,
                mode="xlsx",
                filter="Viloyat",
                value="Toshkent",
                group="Tuman",
            ),
        )
        path = "/" + resp.json()["id"]
        self.assertEqual(
            client.get(path, headers={"x-owner": "b" * 64}).status_code, 404
        )
        self.assertEqual(client.get(path + "/result").status_code, 409)
        self.assertEqual(client.post(path).status_code, 409)
        self.assertEqual(client.put(path + "/1", content=b"short").status_code, 400)
        self.assertEqual(
            client.put(path + "/1", content=self.source.read_bytes()).status_code, 200
        )
        with patch("api.publish") as mq, patch("worker.scan") as av:
            self.assertEqual(client.post(path).json()["status"], "queued")
            client.post(path)
            mq.assert_called_once()
            prefix = mq.call_args.args[0]
            worker.process(prefix)
            worker.process(prefix)
            av.assert_called_once()
        self.assertEqual(client.get(path).json()["status"], "ready")
        book = load_workbook(BytesIO(client.get(path + "/result").content))
        self.assertEqual(
            list(book.active.values), [("Guruh", "Soni"), ("Chinoz", 2), ("Parkent", 1)]
        )

    @mock_aws
    @patch.dict(os.environ, {"DOCUMENT_TOKEN": "x" * 32})
    def test_two_parts(self):
        storage.s3.cache_clear()
        self.addCleanup(storage.s3.cache_clear)
        storage.s3().create_bucket(Bucket=storage.BUCKET)
        client = TestClient(app, headers={"x-token": "x" * 32, "x-owner": "a" * 64})
        path = (
            "/" + client.post("/", json={"mode": "csv", "size": PART + 1}).json()["id"]
        )
        client.put(path + "/2", content=b"b")
        self.assertEqual(client.post(path).status_code, 409)
        client.put(path + "/1", content=b"a" * PART)
        with patch("api.publish") as mq:
            self.assertEqual(client.post(path).status_code, 200)
            result = storage.s3().get_object(
                Bucket=storage.BUCKET, Key=mq.call_args.args[0] + "source"
            )
            self.assertEqual(result["Body"].read(), b"a" * PART + b"b")
