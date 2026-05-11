import psycopg2
import sys

def clean_db():
    try:
        conn = psycopg2.connect(
            dbname="BIM-BOT",
            user="agente_antigravity",
            password="7EXxerRQq2",
            host="localhost",
            port="5432"
        )
        conn.autocommit = True
        cur = conn.cursor()
        
        print("CONECTADO A BIM-BOT")
        print("Limpianzo tablas...")
        
        cur.execute("TRUNCATE TABLE gabim_datum.fact_grillas, gabim_datum.dim_niveles RESTART IDENTITY CASCADE;")
        
        print("BASE DE DATOS LIMPIA")
        
        cur.close()
        conn.close()
    except Exception as e:
        print(f"Error: {str(e)}")
        sys.exit(1)

if __name__ == "__main__":
    clean_db()
