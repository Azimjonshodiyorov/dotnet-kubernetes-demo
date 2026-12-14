"""Offline signing only. Do not copy this script's input keys into Docker."""

import argparse
from getpass import getpass
from pathlib import Path

from pyhanko.sign import signers
from pyhanko.pdf_utils.incremental_writer import IncrementalPdfFileWriter
from pyhanko.pdf_utils.reader import PdfFileReader
from pyhanko.sign.validation import validate_pdf_signature
from pyhanko.keys import load_cert_from_pemder
from pyhanko_certvalidator import ValidationContext


def sign(source, output, key, password):
    signer = signers.SimpleSigner.load_pkcs12(str(key), passphrase=password)
    if not signer:
        raise ValueError("PKCS#12 kalit yoki parol noto‘g‘ri")
    with source.open("rb") as stream:
        writer = IncrementalPdfFileWriter(stream)
        signed = signers.sign_pdf(
            writer, signers.PdfSignatureMetadata(field_name="Approval"), signer=signer
        )
        with output.open("xb") as result:
            result.write(signed.getvalue())


def verify(source, root):
    trust = ValidationContext(
        trust_roots=[load_cert_from_pemder(str(root))], allow_fetching=False
    )
    with source.open("rb") as stream:
        pdf = PdfFileReader(stream)
        signatures = pdf.embedded_signatures
        results = [
            validate_pdf_signature(s, signer_validation_context=trust)
            for s in signatures
        ]
        return (
            bool(results)
            and all(r.bottom_line for r in results)
            and results[-1].coverage.name == "ENTIRE_FILE"
        )


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("source", type=Path)
    args = parser.add_mutually_exclusive_group(required=True)
    args.add_argument("--verify", type=Path, metavar="ROOT")
    args.add_argument("--key", type=Path)
    parser.add_argument("--out", type=Path)
    options = parser.parse_args()
    if options.verify:
        if not verify(options.source, options.verify):
            raise SystemExit("Imzo tasdiqlanmadi")
        print("Imzo tekshirildi")
    elif options.out:
        sign(
            options.source,
            options.out,
            options.key,
            getpass("PKCS#12 paroli: ").encode(),
        )
    else:
        parser.error("--out kerak")
