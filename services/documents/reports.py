"""Bounded CSV projection, grouping and print output."""

import csv
import sqlite3
from pathlib import Path
from contextlib import closing

import xlsxwriter
from reportlab.pdfgen.canvas import Canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.pagesizes import landscape, A4
from reportlab.lib.utils import simpleSplit


def records(source, spec):
    with source.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.reader(stream, strict=True)
        fields = next(reader, [])
        cols = spec["columns"] or fields
        if (
            not fields
            or len(fields) > 128
            or len(set(fields)) != len(fields)
            or any(not f.strip() or len(f) > 120 for f in fields)
        ):
            raise ValueError("header")
        indices = [fields.index(c) for c in cols]
        match = fields.index(spec["filter"]) if spec["filter"] else None
        group = fields.index(spec["group"]) if spec["group"] else None
        yield ["Guruh", "Soni"] if group is not None else cols
        with closing(sqlite3.connect(source.with_suffix(".db"))) as db:
            db.execute("CREATE TABLE counts (label TEXT PRIMARY KEY, n INTEGER)")
            for row in reader:
                if len(row) != len(fields) or any(len(x) > 32767 for x in row):
                    raise ValueError("row")
                if match is not None and row[match] != spec["value"]:
                    continue
                if group is None:
                    yield [row[i] for i in indices]
                else:
                    db.execute(
                        "INSERT INTO counts VALUES (?, 1) ON CONFLICT(label) DO UPDATE SET n=n+1",
                        (row[group],),
                    )
            if group is not None:
                yield from db.execute("SELECT label,n FROM counts ORDER BY label")


def excel(rows, target):
    header = next(rows)
    with xlsxwriter.Workbook(
        str(target),
        {
            "constant_memory": True,
            "tmpdir": str(target.parent),
            "strings_to_urls": False,
            "strings_to_formulas": False,
        },
    ) as book:
        style = book.add_format(
            {"bold": True, "bg_color": "#124863", "font_color": "#FFFFFF"}
        )

        def sheet():
            page = book.add_worksheet()
            page.freeze_panes(1, 0)
            page.set_column(0, len(header) - 1, 26)
            page.write_row(0, 0, header, style)
            return page

        page = sheet()
        n = 0
        for row in rows:
            if n == 1048575:
                page.autofilter(0, 0, n, len(header) - 1)
                page, n = sheet(), 0
            n += 1
            page.write_row(n, 0, row)
        page.autofilter(0, 0, n, len(header) - 1)


def printable(rows, target, title, job):
    from reportlab.graphics.barcode import createBarcodeDrawing

    font = "DejaVu"
    pdfmetrics.registerFont(
        TTFont(font, "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf")
    )
    w, h = landscape(A4)
    pdf = Canvas(str(target), pagesize=(w, h))
    header = next(rows)
    if len(header) > 8 or any(len(c) > 100 for c in header):
        raise ValueError("layout")
    width = (w - 64) / len(header)

    def draw(row, y, heading=False):
        lines = [simpleSplit(str(v), font, 9, width - 10) for v in row]
        height = 12 * max(1, *(len(x) for x in lines)) + 8
        if y - height < 35:
            return None
        pdf.setFillColorRGB(*((0.06, 0.26, 0.37) if heading else (0.94, 0.97, 0.98)))
        pdf.rect(32, y - height, w - 64, height - 1, fill=1, stroke=0)
        pdf.setFillColor("white" if heading else "#12374B")
        pdf.setFont(font, 9)
        for i, cells in enumerate(lines):
            for j, line in enumerate(cells):
                pdf.drawString(37 + i * width, y - 14 - j * 12, line)
        return y - height

    def start():
        pdf.setFillColor("#12374B")
        pdf.setFont(font, 17)
        pdf.drawString(32, h - 39, title)
        pdf.setFont(font, 8)
        pdf.drawString(32, 18, f"{job}    /    {pdf.getPageNumber()}")
        createBarcodeDrawing("QR", value=job, width=55, height=55).drawOn(
            pdf, w - 85, h - 58
        )
        return draw(header, h - 62, True)

    y = start()
    for n, row in enumerate(rows):
        if n >= 10000:
            raise ValueError("pdf_limit")
        y = draw(row, y)
        if y is None:
            pdf.showPage()
            y = draw(row, start())
            if y is None:
                raise ValueError("layout")
    pdf.save()


def generate(source: Path, target: Path, spec, job):
    rows = records(source, spec)
    if target.suffix == ".xlsx":
        excel(rows, target)
    elif target.suffix == ".pdf":
        printable(rows, target, spec["title"], job)
    else:
        with target.open("w", encoding="utf-8-sig", newline="") as out:
            writer = csv.writer(out)
            for row in rows:
                writer.writerow(
                    [
                        "'" + x
                        if isinstance(x, str)
                        and x.lstrip().startswith(("=", "+", "-", "@"))
                        else x
                        for x in row
                    ]
                )
