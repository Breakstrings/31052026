---
trigger: always_on
glob: "**/*.{cs,xaml,addin,csproj,sln,ts,json}"
description: Reglas de Arquitectura y Desarrollo para el Servidor MCP de Revit 2026 (GABIM)
---

# 🏗️ Protocolo de Desarrollo MCP GABIM (Revit 2026)

Este documento establece las reglas críticas de ingeniería para la implementación del servidor MCP (Model Context Protocol) dentro del ecosistema GABIM, asegurando estabilidad, aislamiento y rendimiento.

## 1. Arquitectura del Servidor (Topología B)
- **Modo**: In-Process (Dentro de Revit.exe).
- **Runtime**: .NET 8.0 (Revit 2026+).
- **Transporte**: Server-Sent Events (SSE) sobre HTTP (Kestrel).
- **Puerto por defecto**: 5000.

## 2. Reglas de Oro de Ingeniería

### 2.1 Aislamiento de Dependencias (Anti-DLL Hell)
- **MANDATORIO**: Todo el servidor MCP debe cargarse en un `AssemblyLoadContext` (ALC) aislado.
- **Herramienta**: Usar `Nice3point.Revit.Toolkit` para gestionar el aislamiento automáticamente.
- **Prohibición**: No cargar dependencias modernas (System.Text.Json, Microsoft.Extensions.*) en el contexto global de Revit.

### 2.2 Gestión de Hilos (Threading)
- **Principio**: Revit es Single-Threaded (STA).
- **Mecanismo**: Las llamadas MCP (hilos de fondo) **NUNCA** deben tocar la API de Revit directamente.
- **Patrón**: Usar `RevitTask` (Revit.Async) para puentear hilos de fondo con el hilo de la UI.
- **Sincronización**: Utilizar `TaskCompletionSource` para devolver resultados desde el hilo de Revit al servidor MCP de forma asíncrona.

### 2.3 Estructura de Servicios (Disciplina Arquitectura)
- **Alta Cohesión**: Los servicios se agrupan por disciplina (Niveles, Grillas, Muros, etc.).
- **Registro**: Utilizar `ExternalServiceRegistry` para registrar servidores `IMultiServerService`.
- **Nomenclatura**: Prefijo de pestaña `ARQUI_GEM`.

## 3. Especificación MCP (Resources, Tools, Prompts)

### 3.1 Tools (Escritura/Acción)
- Deben requerir confirmación humana para acciones destructivas.
- Implementar validación estricta de parámetros antes de entrar al hilo de Revit.

### 3.2 Resources (Lectura/Datos)
- Exponer datos del modelo como URIs (ej. `revit://project/levels`).
- Utilizar `System.Text.Json` para la serialización en el ALC aislado.

### 3.3 Prompts (Guía Experta)
- Encapsular conocimiento BIM (ej. Estándar ISO-19650) en plantillas de prompts para guiar a los LLMs.

## 4. Stack Tecnológico
- **Lenguaje**: C# 12+.
- **Framework**: .NET 8.0.
- **Web Server**: ASP.NET Core Kestrel (Embebido).
- **UI**: WPF (net8.0-windows).
- **Transporte**: SSE (Server-Sent Events).
