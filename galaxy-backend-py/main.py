import os
import uvicorn
from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from pydantic import BaseModel
import asyncpg
from dotenv import load_dotenv

load_dotenv()

app = FastAPI(title="GABIM Galaxy API (Python 🐍)")

# CORS
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)

# Database connection pool
pool = None

class Nivel(BaseModel):
    nombre: str
    elevacion: float
    altura: float

@app.on_event("startup")
async def startup():
    global pool
    db_url = os.getenv("DATABASE_URL", "postgresql://postgres:admin@localhost/galaxy_bim")
    try:
        pool = await asyncpg.create_pool(db_url)
        print("Connected to PostgreSQL 18 via Python")
    except Exception as e:
        print(f"Error connecting to DB: {e}. Server will continue without DB.")

@app.on_event("shutdown")
async def shutdown():
    if pool:
        await pool.close()

@app.get("/health")
async def health():
    return {"status": "healthy", "engine": "Python/FastAPI", "db_connected": pool is not None}

if __name__ == "__main__":
    uvicorn.run(
        app, 
        host="127.0.0.1", 
        port=8665,
        ssl_keyfile="../certs/key.pem",
        ssl_certfile="../certs/cert.pem"
    )
