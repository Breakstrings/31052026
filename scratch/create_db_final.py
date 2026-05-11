import psycopg2
from psycopg2 import sql

db_user = 'agente_antigravity'
db_pass = '7EXxerRQq2'
db_name = "BIM-BOT"

try:
    # Conectar a 'postgres' para crear la nueva DB
    conn = psycopg2.connect(dbname='postgres', user=db_user, password=db_pass, host='localhost')
    conn.autocommit = True
    cur = conn.cursor()
    
    try:
        cur.execute(sql.SQL("CREATE DATABASE {}").format(sql.Identifier(db_name)))
        print(f"✅ Base de datos '{db_name}' creada exitosamente.")
    except psycopg2.errors.DuplicateDatabase:
        print(f"ℹ️ La base de datos '{db_name}' ya existe.")
    
    cur.close()
    conn.close()
except Exception as e:
    print(f"❌ Error fatal: {e}")
