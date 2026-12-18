import hashlib
import logging
import re
import socket
import struct
import subprocess
import tempfile
import time
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

import httpx
from pypdf import PdfReader

from reports import generate
from storage import BUCKET, QUEUE, s3, channel, read, write


def scan(source):
    with (
        socket.create_connection(("clamav", 3310), timeout=120) as conn,
        source.open("rb") as data,
    ):
        conn.sendall(b"zINSTREAM\0")
        while chunk := data.read(65536):
            conn.sendall(struct.pack(">I", len(chunk)) + chunk)
        conn.sendall(bytes(4))
        reply = conn.makefile("rb").read(1024).rstrip(b"\0\n")
        if reply != b"stream: OK":
            raise ValueError("scan")


def convert(source, target, spec, uid):
    mode = spec["mode"]
    if mode in ("xlsx", "csv", "pdf"):
        generate(source, target, spec, uid)
    elif mode in ("office", "docx"):
        name = "source." + ("xlsx" if mode == "office" else "docx")
        with (
            source.open("rb") as stream,
            httpx.stream(
                "POST",
                "http://gotenberg:3000/forms/libreoffice/convert",
                files={"files": (name, stream)},
                timeout=120,
            ) as response,
            target.open("wb") as out,
        ):
            response.raise_for_status()
            for chunk in response.iter_bytes():
                out.write(chunk)
                if out.tell() > 128 * 1024**2:
                    raise ValueError("output")
    elif mode == "ocr":
        subprocess.run(
            [
                "tesseract",
                str(source),
                str(target.with_suffix("")),
                "-l",
                "uzb+rus+eng",
            ],
            timeout=120,
            check=True,
            stderr=subprocess.DEVNULL,
        )
    elif mode == "text":
        with target.open("w", encoding="utf8") as out:
            for page in PdfReader(source).pages:
                out.write((page.extract_text() or "") + "\n")


def process(prefix):
    if read(prefix + "state")["status"] in ("ready", "failed"):
        return
    spec = read(prefix + "job")["spec"]
    ext = {"docx": "pdf", "office": "pdf", "ocr": "txt", "text": "txt"}.get(
        spec["mode"], spec["mode"]
    )
    with tempfile.TemporaryDirectory() as tmp:
        source, target = Path(tmp) / "source", Path(tmp) / ("report." + ext)
        write(prefix + "state", {"status": "checking"})
        s3().download_file(BUCKET, prefix + "source", str(source))
        if source.stat().st_size != spec["size"]:
            raise ValueError("size")
        # Large CSV is parsed only as text and is never served as the original.
        scanned = source.stat().st_size <= 32 * 1024**2
        if scanned:
            scan(source)
        elif spec["mode"] not in ("xlsx", "csv"):
            raise ValueError("size")
        write(prefix + "state", {"status": "processing"})
        convert(source, target, spec, prefix.split("/")[-2])
        with target.open("rb") as stream:
            digest = hashlib.file_digest(stream, "sha256").hexdigest()
        s3().upload_file(str(target), BUCKET, prefix + "result")
        write(
            prefix + "state",
            dict(
                status="ready",
                extension=ext,
                sha256=digest,
                bytes=target.stat().st_size,
                scanned=scanned,
            ),
        )


def consume(ch, method, properties, body):
    prefix = body.decode("ascii", errors="replace")
    if not re.fullmatch(r"processing/[a-f0-9]{64}/[0-9a-f-]{36}/", prefix):
        ch.basic_reject(method.delivery_tag, requeue=False)
        return
    with ThreadPoolExecutor(1) as pool:
        task = pool.submit(process, prefix)
        while not task.done():
            ch.connection.sleep(0.5)
        try:
            task.result()
        except Exception as exc:
            logging.error(
                "Document %s failed: %s", prefix.split("/")[-2], type(exc).__name__
            )
            write(prefix + "state", {"status": "failed", "error": type(exc).__name__})
    ch.basic_ack(method.delivery_tag)


if __name__ == "__main__":
    while True:
        try:
            queue = channel()
            queue.basic_qos(prefetch_count=1)
            queue.basic_consume(QUEUE, consume)
            queue.start_consuming()
        except Exception as exc:
            logging.error("Worker disconnected: %s", type(exc).__name__)
            time.sleep(5)
