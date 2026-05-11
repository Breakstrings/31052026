use std::f64;

/// Tolerancia mínima requerida por Revit: ~1.6mm (0.005249 pies)
/// Utilizaremos un margen seguro en metros: 0.002 metros (2mm)
pub const TOLERANCIA_SEGURA_METROS: f64 = 0.002;
/// Épsilon para errores de redondeo de punto flotante en cálculo de colinealidad
pub const EPSILON_COLINEALIDAD: f64 = 1e-6;

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Vector3D {
    pub x: f64,
    pub y: f64,
    pub z: f64,
}

impl Vector3D {
    pub fn new(x: f64, y: f64, z: f64) -> Self {
        Self { x, y, z }
    }

    pub fn restar(&self, otro: &Vector3D) -> Self {
        Self {
            x: self.x - otro.x,
            y: self.y - otro.y,
            z: self.z - otro.z,
        }
    }

    pub fn magnitud(&self) -> f64 {
        (self.x * self.x + self.y * self.y + self.z * self.z).sqrt()
    }

    pub fn normalizar(&self) -> Self {
        let mag = self.magnitud();
        if mag == 0.0 {
            return *self;
        }
        Self {
            x: self.x / mag,
            y: self.y / mag,
            z: self.z / mag,
        }
    }

    pub fn producto_punto(&self, otro: &Vector3D) -> f64 {
        self.x * otro.x + self.y * otro.y + self.z * otro.z
    }
}

pub struct SanitizadorTopologico;

impl SanitizadorTopologico {
    /// Evalúa si un micro-segmento debe ser absorbido por su colinealidad con el segmento previo.
    /// Retorna `true` si son colineales y `false` si forman una esquina dura.
    pub fn debe_absorberse(
        p1: &Vector3D, // Inicio del segmento anterior
        p2: &Vector3D, // Intersección (inicio del micro-segmento)
        p3: &Vector3D, // Fin del micro-segmento
    ) -> bool {
        let vec1 = p2.restar(p1); // Vector entrante
        let vec2 = p3.restar(p2); // Micro-segmento

        let mag_v2 = vec2.magnitud();

        // 1. Validar Tolerancia Geométrica de Revit
        if mag_v2 >= TOLERANCIA_SEGURA_METROS {
            return false; // Es válido, no necesita absorción
        }

        // 2. Validar Topología (Álgebra Lineal: Producto Punto)
        let norm_v1 = vec1.normalizar();
        let norm_v2 = vec2.normalizar();

        let dot = norm_v1.producto_punto(&norm_v2);

        // Si dot ≈ 1.0, son colineales (van en la misma dirección)
        // |1.0 - (u · v)| < ε
        (1.0 - dot).abs() < EPSILON_COLINEALIDAD
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn test_absorcion_colineal() {
        let p1 = Vector3D::new(0.0, 0.0, 0.0);
        let p2 = Vector3D::new(1.0, 0.0, 0.0);
        let p3 = Vector3D::new(1.001, 0.0, 0.0); // Micro-segmento de 1mm (menor a 2mm)

        // Debería absorberse porque es un milímetro en la misma línea recta (X+)
        assert_eq!(SanitizadorTopologico::debe_absorberse(&p1, &p2, &p3), true);
    }

    #[test]
    fn test_rechazo_esquina_dura() {
        let p1 = Vector3D::new(0.0, 0.0, 0.0);
        let p2 = Vector3D::new(1.0, 0.0, 0.0);
        let p3 = Vector3D::new(1.0, 0.001, 0.0); // Micro-segmento de 1mm en Y+ (perpendicular)

        // No debería absorberse, es una esquina, aunque sea microscópica
        assert_eq!(SanitizadorTopologico::debe_absorberse(&p1, &p2, &p3), false);
    }
}
