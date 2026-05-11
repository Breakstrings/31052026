import requests
import json
import warnings

warnings.filterwarnings("ignore")

def test_connection():
    url = "https://127.0.0.1:8665/api/batch/levels"
    payload = {
        "levels": [
            {
                "nombre_nivel": "Test_Python_Final",
                "elevacion_base_m": 20.0,
                "altura_entrepiso_m": 4.0,
                "tipo_nivel": "Estructural",
                "crear_planta": True
            }
        ]
    }
    
    headers = {'Content-Type': 'application/json'}
    
    try:
        print("Enviando peticion HTTPS a " + url)
        response = requests.post(url, json=payload, headers=headers, verify=False)
        print("Status Code: " + str(response.status_code))
        print("Respuesta: " + response.text)
    except Exception as e:
        print("Error de conexion: " + str(e))

if __name__ == "__main__":
    test_connection()
