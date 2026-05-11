# 🏗️ GABIM: Dibujo a BIM (Revit 2026)

**GABIM** es el motor de infraestructura que convierte dibujos y esquemas en modelos BIM inteligentes de alta precisión (**LOD 500**) de forma automática.

## 🚀 Resumen Ultracorto
- **¿Qué hace?**: Digitaliza la intención de diseño (dibujos/JSON) y la inyecta directamente en Revit 2026.
- **¿Cómo?**: Utiliza el **Model Context Protocol (MCP)** sobre .NET 8 con aislamiento total de dependencias.
- **Misión**: Eliminar el modelado manual tedioso y reemplazarlo por flujos de trabajo orquestados por agentes de IA.

## 🛠️ Stack Tecnológico
- **Core**: .NET 8 / C# 12
- **Protocolo**: MCP (Model Context Protocol) via SSE/Kestrel
- **Aislamiento**: AssemblyLoadContext (Anti-DLL Hell)
- **Target**: Autodesk Revit 2026+

## 📄 Licencia
Este proyecto está bajo la **Apache License 2.0**. Ver [LICENSE](LICENSE) para más detalles.

---
*Transformando trazos en estructuras.*
