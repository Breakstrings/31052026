# Contribuyendo a GABIM 🏗️

¡Gracias por tu interés en contribuir a GABIM! Este proyecto busca revolucionar la forma en que interactuamos con Revit mediante el protocolo MCP y la digitalización inteligente.

## 📜 Acuerdo de Licencia de Colaborador (CLA)

Para mantener la integridad legal del proyecto y permitir su crecimiento futuro (incluyendo posibles adquisiciones o cambios de licenciamiento comercial), requerimos que todos los colaboradores acepten que sus contribuciones se realizan bajo los términos de la **Apache License 2.0**.

Al enviar un Pull Request, declaras que:
1. Tienes el derecho legal de enviar el código.
2. Otorgas a los mantenedores del proyecto el derecho perpetuo e irrevocable de utilizar y redistribuir tu contribución.

## 🛠️ Estándares de Ingeniería

GABIM no es solo código; es ingeniería de precisión.
- **LOD 500 para Código**: Tu código debe ser limpio, autodocumentado y estar listo para "fabricación" (producción).
- **Aislamiento**: Respeta el uso de `AssemblyLoadContext` para evitar conflictos de DLLs.
- **Threading**: Nunca toques la API de Revit fuera del hilo principal. Usa `RevitTask` siempre.

## 🚀 Proceso de Pull Request

1. Haz un Fork del repositorio.
2. Crea una rama para tu feature (`git checkout -b feature/MiGranIdea`).
3. Asegúrate de que el proyecto compila en .NET 8.
4. Envía tu PR con una descripción clara de los cambios.

---
*GABIM: Building the future of BIM, one line of code at a time.*
