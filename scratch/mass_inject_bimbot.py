import requests
import json
import warnings

warnings.filterwarnings("ignore")

def inject_project():
    base_url = "https://127.0.0.1:8665/api/batch"
    
    # Datos extraidos del JSON maestro
    levels_data = {
        "levels": [
            {"nombre_nivel": "NV-CM", "elevacion_base_m": -1.5, "altura_entrepiso_m": 1.5, "tipo_nivel": "Cimentacion", "crear_planta": True},
            {"nombre_nivel": "NV-00", "elevacion_base_m": 0.0, "altura_entrepiso_m": 3.0, "tipo_nivel": "Estructural", "crear_planta": True},
            {"nombre_nivel": "NV-01", "elevacion_base_m": 3.0, "altura_entrepiso_m": 3.0, "tipo_nivel": "Estructural", "crear_planta": True},
            {"nombre_nivel": "NV-02", "elevacion_base_m": 6.0, "altura_entrepiso_m": 3.0, "tipo_nivel": "Estructural", "crear_planta": True},
            {"nombre_nivel": "Cubierta", "elevacion_base_m": 9.0, "altura_entrepiso_m": 0.0, "tipo_nivel": "Cubierta", "crear_planta": True}
        ]
    }
    
    grids_data = {
        "grids": [
            {"name": "1-A-B", "start_x_m": 0.0, "start_y_m": 0.0, "end_x_m": 3.0, "end_y_m": 0.0, "nombre_nivel": "NV-00", "origen": "A", "destino": "B"},
            {"name": "1-B-C", "start_x_m": 3.0, "start_y_m": 0.0, "end_x_m": 7.0, "end_y_m": 0.0, "nombre_nivel": "NV-00", "origen": "B", "destino": "C"},
            {"name": "1-C-D", "start_x_m": 7.0, "start_y_m": 0.0, "end_x_m": 10.0, "end_y_m": 0.0, "nombre_nivel": "NV-00", "origen": "C", "destino": "D"},
            {"name": "1-D-E", "start_x_m": 10.0, "start_y_m": 0.0, "end_x_m": 13.0, "end_y_m": 0.0, "nombre_nivel": "NV-00", "origen": "D", "destino": "E"},
            {"name": "2-A-B", "start_x_m": 0.0, "start_y_m": 3.0, "end_x_m": 3.0, "end_y_m": 3.0, "nombre_nivel": "NV-00", "origen": "A", "destino": "B"},
            {"name": "2-B-C", "start_x_m": 3.0, "start_y_m": 3.0, "end_x_m": 7.0, "end_y_m": 3.0, "nombre_nivel": "NV-00", "origen": "B", "destino": "C"},
            {"name": "2-C-D", "start_x_m": 7.0, "start_y_m": 3.0, "end_x_m": 10.0, "end_y_m": 3.0, "nombre_nivel": "NV-00", "origen": "C", "destino": "D"},
            {"name": "2-D-E", "start_x_m": 10.0, "start_y_m": 3.0, "end_x_m": 13.0, "end_y_m": 3.0, "nombre_nivel": "NV-00", "origen": "D", "destino": "E"},
            {"name": "3-A-B", "start_x_m": 0.0, "start_y_m": 6.0, "end_x_m": 3.0, "end_y_m": 6.0, "nombre_nivel": "NV-00", "origen": "A", "destino": "B"},
            {"name": "3-B-C", "start_x_m": 3.0, "start_y_m": 6.0, "end_x_m": 7.0, "end_y_m": 6.0, "nombre_nivel": "NV-00", "origen": "B", "destino": "C"},
            {"name": "3-C-D", "start_x_m": 7.0, "start_y_m": 6.0, "end_x_m": 10.0, "end_y_m": 6.0, "nombre_nivel": "NV-00", "origen": "C", "destino": "D"},
            {"name": "3-D-E", "start_x_m": 10.0, "start_y_m": 6.0, "end_x_m": 13.0, "end_y_m": 6.0, "nombre_nivel": "NV-00", "origen": "D", "destino": "E"},
            {"name": "4-A-B", "start_x_m": 0.0, "start_y_m": 9.0, "end_x_m": 3.0, "end_y_m": 9.0, "nombre_nivel": "NV-00", "origen": "A", "destino": "B"},
            {"name": "4-B-C", "start_x_m": 3.0, "start_y_m": 9.0, "end_x_m": 7.0, "end_y_m": 9.0, "nombre_nivel": "NV-00", "origen": "B", "destino": "C"},
            {"name": "4-C-D", "start_x_m": 7.0, "start_y_m": 9.0, "end_x_m": 10.0, "end_y_m": 9.0, "nombre_nivel": "NV-00", "origen": "C", "destino": "D"},
            {"name": "4-D-E", "start_x_m": 10.0, "start_y_m": 9.0, "end_x_m": 13.0, "end_y_m": 9.0, "nombre_nivel": "NV-00", "origen": "D", "destino": "E"}
        ]
    }
    
    headers = {'Content-Type': 'application/json'}
    
    try:
        # 1. Inyectar Niveles
        print("Enviando BATCH NIVELES...")
        resp_l = requests.post(f"{base_url}/levels", json=levels_data, headers=headers, verify=False)
        print("Status Niveles: " + str(resp_l.status_code))
        
        # 2. Inyectar Grillas
        print("Enviando BATCH GRILLAS...")
        resp_g = requests.post(f"{base_url}/grids", json=grids_data, headers=headers, verify=False)
        print("Status Grillas: " + str(resp_g.status_code))
        
        print("Inyeccion masiva completada con exito.")
        
    except Exception as e:
        print("Error en la inyeccion masiva: " + str(e))

if __name__ == "__main__":
    inject_project()
