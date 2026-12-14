import json
import os
from functools import lru_cache

import boto3
from botocore.config import Config
import pika

BUCKET = os.getenv("BUCKET", "demo-archive")
QUEUE = "documents.v1"


@lru_cache
def s3():
    return boto3.client(
        "s3",
        endpoint_url=os.getenv("S3_ENDPOINT"),
        region_name="us-east-1",
        config=Config(
            signature_version="s3v4",
            s3={"addressing_style": "path"},
            request_checksum_calculation="when_required",
        ),
    )


def read(key):
    return json.loads(s3().get_object(Bucket=BUCKET, Key=key)["Body"].read())


def write(key, data):
    s3().put_object(Bucket=BUCKET, Key=key, Body=json.dumps(data).encode())


def channel():
    conn = pika.BlockingConnection(
        pika.ConnectionParameters(
            os.getenv("MQ_HOST", "rabbitmq"),
            heartbeat=90,
            blocked_connection_timeout=30,
            credentials=pika.PlainCredentials(
                os.getenv("MQ_USER", "demo"), os.environ["MQ_PASSWORD"]
            ),
        )
    )
    ch = conn.channel()
    ch.queue_declare(queue=QUEUE, durable=True)
    return ch


def publish(prefix):
    ch = channel()
    try:
        ch.confirm_delivery()
        ch.basic_publish(
            "",
            QUEUE,
            prefix.encode(),
            mandatory=True,
            properties=pika.BasicProperties(delivery_mode=2),
        )
    finally:
        ch.connection.close()
