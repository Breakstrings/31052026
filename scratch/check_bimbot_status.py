import psycopg2
import sys

def check_tables():
    try:
        conn = psycopg2.connect(
            dbname="BIM-BOT",
            user="agente_antigravity",
            password="7EXxerRQq2",
            host="localhost",
            port="5432"
        )
        cur = conn.cursor()
        
        print("--- ESTADO DE INFRAESTRUCTURA BIM-BOT ---")
        
        # Consultar Niveles
        cur.execute("SELECT count(*) FROM gabim_datum.dim_niveles;")
        niveles_count = cur.fetchone()[0]
        print(f"Niveles registrados: {niveles_count}")
        
        # Consultar Grillas
        cur.execute("SELECT count(*) FROM gabim_datum.fact_grillas;")
        grillas_count = cur.fetchone()[0]
        print(f"Segmentos de grilla registrados: {grillas_count}")
        
        print("-----------------------------------------")
        
        cur.close()
        conn.close()
    except Exception as e:
        print(f"Error al consultar DB: {str(e)}")
        sys.exit(1)

if __name__ == "__main__":
    check_tables()
