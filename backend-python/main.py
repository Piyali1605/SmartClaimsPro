import os
import asyncpg
from fastapi import FastAPI
from pydantic import BaseModel

app= FastAPI(title="SmartClaims Python AI & Audit Service")

DATABASE_URL = os.getenv("DATABASE_URL", "")

class AuditLogOut(BaseModel):
    policy_number: str
    plan_code: str
    member_name: str

@app.get('/api/health')
async def health_check():
    return {"service": "SmartClaims.PythonAI", "status": "Healthy"}

@app.get("/api/audit-logs", response_model=list[AuditLogOut])
async def get_audit_logs():
    conn = await asyncpg.connect(DATABASE_URL)
    try:
         
        rows = await conn.fetch("SELECT policy_number, plan_code, member_name FROM ai_schema.policy_audit_logs ORDER BY id DESC")
        return [dict(r) for r in rows]
    finally:
        await conn.close()