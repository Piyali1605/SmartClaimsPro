import asyncio
import json
import os
from contextlib import asynccontextmanager
import aio_pika
import asyncpg
from fastapi import FastAPI
from pydantic import BaseModel

DATABASE_URL = os.getenv("DATABASE_URL", "")
RABBITMQ_URL = os.getenv("RABBITMQ_URL", "")
QUEUE_NAME = "policy_purchased_queue"


async def consume_policy_purchases():
    # Retry loop in case RabbitMQ takes an extra second to accept connections
    while True:
        try:
            connection = await aio_pika.connect_robust(RABBITMQ_URL)
            channel = await connection.channel()
            queue = await channel.declare_queue(QUEUE_NAME, durable=True)

            async with queue.iterator() as queue_iter:
                async for message in queue_iter:
                    async with message.process():
                        data = json.loads(message.body.decode())
                        conn = await asyncpg.connect(DATABASE_URL)
                        try:
                            # Write a parameterized INSERT query into ai_schema.policy_audit_logs
                            # columns: (policy_number, plan_code, member_name) using $1, $2, $3
                            
                            await conn.execute(
                                "INSERT INTO ai_schema.policy_audit_logs(policy_number, plan_code, member_name) Values($1, $2,$3) ON CONFLICT (policy_number) DO NOTHING",
                                data["policy_number"],
                                data["plan_code"],
                                data["member_name"],
                            )
                            print(f"[RabbitMQ Consumer] Logged policy: {data['policy_number']}")
                        finally:
                            await conn.close()
        except Exception as ex:
            print(f"[RabbitMQ Consumer] Reconnecting in 5s due to: {ex}")
            await asyncio.sleep(5)


@asynccontextmanager
async def lifespan(app: FastAPI):
    # TODO 2: Start consume_policy_purchases() as a background asyncio task
    task = asyncio.create_task(consume_policy_purchases())  
    yield
    task.cancel()


# Pass lifespan=lifespan into FastAPI(...)
app = FastAPI(title="SmartClaims Python AI & Audit Service", lifespan=lifespan)


class AuditLogOut(BaseModel):
    policy_number: str
    plan_code: str
    member_name: str


@app.get("/api/health")
async def health_check():
    return {"service": "SmartClaims.PythonAI", "status": "Healthy"}


@app.get("/api/audit-logs", response_model=list[AuditLogOut])
async def get_audit_logs():
    conn = await asyncpg.connect(DATABASE_URL)
    try:
        rows = await conn.fetch(
            "SELECT policy_number, plan_code, member_name FROM ai_schema.policy_audit_logs ORDER BY id DESC"
        )
        return [dict(r) for r in rows]
    finally:
        await conn.close()
