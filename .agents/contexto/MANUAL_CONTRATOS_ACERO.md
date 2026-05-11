# Manual de Llenado: Contratos de Acero Estructural (LOD 500)

Este archivo es la **plantilla oficial** que el ingeniero estructural debe llenar para definir
los parámetros de acero de cada tipo de elemento. El sistema ETL (.NET 10) leerá esta 
información y la almacenará en la base de datos `galaxy_bim_fabricacion`.

---

## Instrucciones

1. Por cada tipo de elemento (Ej: `C1`, `VC-01`, `Z-1`), copie el bloque JSON correspondiente.
2. Modifique **únicamente** los valores numéricos (diámetros, cantidades, espaciamientos).
3. No modifique las llaves (`"diameter_mm"`, `"quantity"`, etc.).
4. Guarde este archivo y notifique al equipo de desarrollo para la ingesta en la BD.

---

## Plantilla: Columna

```json
{
  "metadata": {
    "family_name": "Columna_Rectangular_[ANCHO]x[ALTO]",
    "category": "Structural Columns",
    "mark": "[MARK]"
  },
  "parameters": {
    "dimensions": {
      "Width": { "value": 0.00, "unit": "m", "scope": "type" },
      "Depth": { "value": 0.00, "unit": "m", "scope": "type" }
    }
  },
  "rebar": {
    "cover_mm": 40,
    "layout_type": "Column_Ties",
    "longitudinal": {
      "diameter_mm": 0,
      "quantity": 0
    },
    "transversal": {
      "type": "Stirrup_Closed",
      "diameter_mm": 0,
      "spacing_mm": 0
    }
  }
}
```

### Ejemplo llenado (C1 — 40x40 cm, 8 barras #5, estribos #3 c/15cm):
```json
{
  "metadata": {
    "family_name": "Columna_Rectangular_400x400",
    "category": "Structural Columns",
    "mark": "C1"
  },
  "parameters": {
    "dimensions": {
      "Width": { "value": 0.40, "unit": "m", "scope": "type" },
      "Depth": { "value": 0.40, "unit": "m", "scope": "type" }
    }
  },
  "rebar": {
    "cover_mm": 40,
    "layout_type": "Column_Ties",
    "longitudinal": {
      "diameter_mm": 16,
      "quantity": 8
    },
    "transversal": {
      "type": "Stirrup_Closed",
      "diameter_mm": 10,
      "spacing_mm": 150
    }
  }
}
```

---

## Plantilla: Viga (Cimentación / Amarre / Aérea)

```json
{
  "metadata": {
    "family_name": "Viga_Rectangular_[ANCHO]x[ALTO]",
    "category": "Structural Framing",
    "mark": "[MARK]"
  },
  "parameters": {
    "dimensions": {
      "Width": { "value": 0.00, "unit": "m" },
      "Depth": { "value": 0.00, "unit": "m" }
    }
  },
  "rebar": {
    "cover_mm": 50,
    "layout_type": "Beam_Stirrups",
    "longitudinal_top": {
      "diameter_mm": 0,
      "quantity": 0
    },
    "longitudinal_bottom": {
      "diameter_mm": 0,
      "quantity": 0
    },
    "transversal": {
      "type": "Stirrup_Closed",
      "diameter_mm": 0,
      "spacing_mm": 0
    }
  }
}
```

### Ejemplo llenado (VC-01 — 50x35 cm):
```json
{
  "metadata": {
    "family_name": "Viga_Rectangular_500x350",
    "category": "Structural Framing",
    "mark": "VC-01"
  },
  "parameters": {
    "dimensions": {
      "Width": { "value": 0.50, "unit": "m" },
      "Depth": { "value": 0.35, "unit": "m" }
    }
  },
  "rebar": {
    "cover_mm": 50,
    "layout_type": "Beam_Stirrups",
    "longitudinal_top": {
      "diameter_mm": 16,
      "quantity": 3
    },
    "longitudinal_bottom": {
      "diameter_mm": 16,
      "quantity": 4
    },
    "transversal": {
      "type": "Stirrup_Closed",
      "diameter_mm": 10,
      "spacing_mm": 150
    }
  }
}
```

---

## Plantilla: Zapata

```json
{
  "metadata": {
    "family_name": "Zapata_[ANCHO]x[LARGO]",
    "category": "Structural Foundations",
    "mark": "[MARK]"
  },
  "rebar": {
    "cover_mm": 75,
    "layout_type": "Bottom_Mesh",
    "longitudinal": {
      "diameter_mm": 0,
      "spacing_mm": 0,
      "quantity": 0
    },
    "transversal": {
      "diameter_mm": 0,
      "spacing_mm": 0,
      "quantity": 0
    }
  }
}
```

### Ejemplo llenado (Z-1 — Zapata 1.20x1.20m):
```json
{
  "metadata": {
    "family_name": "Zapata_1200x1200",
    "category": "Structural Foundations",
    "mark": "Z-1"
  },
  "rebar": {
    "cover_mm": 75,
    "layout_type": "Bottom_Mesh",
    "longitudinal": {
      "diameter_mm": 12,
      "spacing_mm": 150,
      "quantity": 7
    },
    "transversal": {
      "diameter_mm": 12,
      "spacing_mm": 150,
      "quantity": 7
    }
  }
}
```

---

## Tabla de Referencia: Diámetros Comerciales (Colombia)

| Designación | Diámetro (mm) | Área (mm²) | Peso (kg/m) |
|-------------|---------------|------------|-------------|
| #2          | 6.35          | 31.67      | 0.249       |
| #3          | 9.53          | 71.26      | 0.560       |
| #4          | 12.70         | 126.68     | 0.994       |
| #5          | 15.88         | 197.93     | 1.552       |
| #6          | 19.05         | 285.02     | 2.235       |
| #7          | 22.23         | 387.94     | 3.042       |
| #8          | 25.40         | 506.71     | 3.973       |

> **Nota:** Para simplificar, en el JSON usamos diámetros nominales redondeados 
> (Ej: 16mm para #5, 12mm para #4, 10mm para #3).
