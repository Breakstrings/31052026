import psycopg2
from psycopg2 import sql

# Lista ampliada de contraseñas probables
passwords = ['postgres', 'admin', '1234', '123456', 'password', 'root', 'admin123', '']
db_name = "BIM-BOT"
success = False

for pw in passwords:
    try:
        conn = psycopg2.connect(dbname='postgres', user='postgres', password=pw, host='localhost', connect_timeout=2)
        conn.autocommit = True
        cur = conn.cursor()
        
        try:
            cur.execute(sql.SQL("CREATE DATABASE {}").format(sql.Identifier(db_name)))
            print(f"DATABASE_CREATED_WITH_PW: {pw}")
        except psycopg2.errors.DuplicateDatabase:
            print(f"DATABASE_ALREADY_EXISTS_WITH_PW: {pw}")
        
        cur.close()
        conn.close()
        success = True
        break
    except Exception:
        continue

if not success:
    print("FAILED_TO_CONNECT_CHECK_PASSWORD")
