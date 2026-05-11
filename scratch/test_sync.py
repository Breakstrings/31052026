import urllib.request
import json
import sys

def check_health():
    try:
        req = urllib.request.Request("http://localhost:5000/health", method="GET")
        with urllib.request.urlopen(req) as response:
            return response.read().decode('utf-8')
    except Exception as e:
        return str(e)

def sync_datums():
    try:
        req = urllib.request.Request("http://localhost:5000/sync_datums", method="GET")
        with urllib.request.urlopen(req) as response:
            data = json.loads(response.read().decode('utf-8'))
            return data
    except urllib.error.HTTPError as e:
        if e.code == 404:
            return {"Success": False, "Message": "Error 404: El endpoint /sync_datums no fue encontrado. Asegúrate de reiniciar el servidor BIM-BOT en Revit para cargar la nueva DLL compilada."}
        return {"Success": False, "Message": str(e)}
    except Exception as e:
        return {"Success": False, "Message": str(e)}

if __name__ == "__main__":
    print("Verificando servidor BIM-BOT...")
    health = check_health()
    print(f"Estado: {health}")
    
    print("\nIniciando sincronización de Grillas y Niveles...")
    result = sync_datums()
    
    if result.get("Success"):
        print("✅ Sincronización exitosa!")
        print("Revisa tu modelo de Revit para ver los nuevos elementos.")
    else:
        print("❌ Fallo en la sincronización.")
        print(f"Detalle: {result.get('Message')}")
