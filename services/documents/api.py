import os
import secrets
from typing import Literal
from uuid import UUID, uuid4

from botocore.exceptions import ClientError
from fastapi import FastAPI, Depends, Header, HTTPException, Request
from fastapi.responses import StreamingResponse
from pydantic import BaseModel, ConfigDict, Field
from starlette.concurrency import run_in_threadpool

from storage import BUCKET, s3, read, write, publish

PART = 8 * 1024**2
app = FastAPI(docs_url=None, redoc_url=None, openapi_url=None)


def owner(x_token: str = Header(), x_owner: str = Header(pattern="^[a-f0-9]{64}$")):
    token = os.environ["DOCUMENT_TOKEN"]
    if len(token) < 32 or not secrets.compare_digest(x_token, token):
        raise HTTPException(403)
    return "processing/" + x_owner + "/"


class Job(BaseModel):
    model_config = ConfigDict(extra="forbid", str_max_length=120)
    size: int = Field(gt=0, le=10 * 1024**3)
    mode: Literal["xlsx", "csv", "pdf", "docx", "office", "text", "ocr"]
    title: str = Field(default="Hisobot", max_length=44)
    columns: list[str] = Field(default_factory=list, max_length=128)
    filter: str = ""
    value: str = ""
    group: str = ""


@app.post("/")
def start(spec: Job, root=Depends(owner)):
    if spec.mode not in ("xlsx", "csv") and spec.size > 32 * 1024**2:
        raise HTTPException(413)
    job = uuid4()
    prefix = root + str(job) + "/"
    upload = s3().create_multipart_upload(Bucket=BUCKET, Key=prefix + "source")
    write(prefix + "job", dict(spec=spec.model_dump(), upload=upload["UploadId"]))
    write(prefix + "state", {"status": "uploading"})
    return {"id": job, "partSize": PART}


def get(prefix, name):
    try:
        return read(prefix + name)
    except ClientError as err:
        if err.response["Error"]["Code"] == "NoSuchKey":
            raise HTTPException(404) from err
        raise


def upload_args(prefix, job):
    return dict(Bucket=BUCKET, Key=prefix + "source", UploadId=job["upload"])


def store_part(prefix, index, data):
    job = get(prefix, "job")
    size = job["spec"]["size"]
    if index < 1 or len(data) != min(PART, size - (index - 1) * PART) or not data:
        raise HTTPException(400)
    result = s3().upload_part(**upload_args(prefix, job), PartNumber=index, Body=data)
    return {"etag": result["ETag"]}


@app.put("/{uid}/{index}")
async def part(uid: UUID, index: int, request: Request, root=Depends(owner)):
    body = bytearray()
    async for chunk in request.stream():
        if len(body) + len(chunk) > PART:
            raise HTTPException(413)
        body.extend(chunk)
    return await run_in_threadpool(
        store_part, root + str(uid) + "/", index, bytes(body)
    )


@app.post("/{uid}")
def finish(uid: UUID, root=Depends(owner)):
    prefix = root + str(uid) + "/"
    job = get(prefix, "job")
    state = get(prefix, "state")
    if state["status"] != "uploading":
        return state
    args = upload_args(prefix, job)
    size = job["spec"]["size"]
    try:
        pages = s3().get_paginator("list_parts").paginate(**args)
        parts = [
            {"ETag": p["ETag"], "PartNumber": p["PartNumber"]}
            for page in pages
            for p in page.get("Parts", [])
        ]
        if [p["PartNumber"] for p in parts] != list(
            range(1, (size + PART - 1) // PART + 1)
        ):
            raise HTTPException(409)
        s3().complete_multipart_upload(**args, MultipartUpload={"Parts": parts})
    except ClientError as err:
        if err.response["Error"]["Code"] != "NoSuchUpload":
            raise
        if (
            s3().head_object(Bucket=BUCKET, Key=prefix + "source")["ContentLength"]
            != size
        ):
            raise HTTPException(409) from err
    write(prefix + "state", {"status": "queued"})
    try:
        publish(prefix)
    except Exception:
        write(prefix + "state", {"status": "uploading"})
        raise HTTPException(503)
    return {"status": "queued"}


@app.get("/{uid}")
def status(uid: UUID, root=Depends(owner)):
    return get(root + str(uid) + "/", "state")


@app.get("/{uid}/result")
def download(uid: UUID, root=Depends(owner)):
    prefix = root + str(uid) + "/"
    if get(prefix, "state")["status"] != "ready":
        raise HTTPException(409)
    stream = s3().get_object(Bucket=BUCKET, Key=prefix + "result")["Body"]

    def chunks():
        try:
            yield from stream.iter_chunks(256 * 1024)
        finally:
            stream.close()

    return StreamingResponse(chunks(), media_type="application/octet-stream")
