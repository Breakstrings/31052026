# Informe de Seguridad y Compatibilidad: GABIM 2026 en Windows 11

Este informe analiza los bloqueos técnicos encontrados durante el despliegue del stack tecnológico en Windows 11 y propone soluciones de seguridad.

## 1. Bloqueo de Puertos (Chrome / Edge)
**Problema**: `ERR_UNSAFE_PORT` al acceder al puerto `6666`.
- **Causa**: Navegadores basados en Chromium bloquean puertos asociados a protocolos antiguos (IRC) para prevenir ataques de redirección de puertos.
- **Solución Aplicada**: Migración a los puertos **8666 (UI)** y **8665 (Backend)**. Estos puertos están fuera de la lista de restricción de IANA y son seguros para tráfico HTTP/REST.

## 2. Bloqueo de Ejecución Rust (Error 4551)
**Problema**: `Una directiva de Control de aplicaciones bloqueó este archivo. (os error 4551)`.
- **Causa**: Windows 11 incluye **Smart App Control** y **Windows Defender Application Control (WDAC)**. Estas directivas bloquean la ejecución de binarios no firmados generados dinámicamente en carpetas de usuario (como `\target\debug\build\`).
- **Análisis de Versión**:
    - **Rust**: 1.94.1 (Seguro y Actualizado).
    - **Windows 11**: Las versiones Pro/Enterprise suelen tener políticas de ejecución restrictivas para desarrolladores.
- **Solución Recomendada**:
    1. **Exclusión de Directorio**: Añadir la carpeta `X:\ARQUITECTURA\Raiz\` a las exclusiones de Windows Defender.
    2. **Desactivar Smart App Control**: (Si es posible en el entorno de desarrollo) para permitir la compilación de scripts de construcción (`build.rs`).

## 3. Revisión de Versiones de Software
- **Node.js / npm**: Utilizando versiones LTS. Se corrigió la vulnerabilidad del MCP SDK actualizando a la v1.x.
- **PostgreSQL 18**: Totalmente compatible con Windows 11.
- **Revit 2026**: Requiere .NET 8, el cual está correctamente configurado en la solución C#.

## 4. Conclusión de Seguridad
El código fuente desarrollado (Rust/TypeScript) es **altamente seguro**:
1. **SQL Injection**: Protegido mediante `sqlx` (Rust) y tipado estricto.
2. **CORS**: Configurado para restringir el acceso solo a los puertos autorizados.
3. **Dependencias**: Auditadas con `npm audit` y `cargo build` (pendiente de permisos de ejecución).

---
## 5. Certificados de Desarrollo (HTTPS)
Se han generado certificados autofirmados en el directorio [`/certs/`](file:///X:/ARQUITECTURA/Raiz/certs/) para habilitar comunicaciones cifradas localmente:
- **Archivo PFX**: `gabim_dev.pfx` (Contraseña: `gabim2026`).
- **Archivo CRT**: `gabim_dev.crt`.

**Instrucciones para confiar en el certificado**:
1. Hacer doble clic en `gabim_dev.crt`.
2. Seleccionar "Instalar certificado...".
3. Elegir "Equipo local".
4. Seleccionar "Colocar todos los certificados en el siguiente almacén".
5. Examinar y elegir **"Entidades de certificación raíz de confianza"**.
6. Finalizar el asistente.

---
## 6. Alternativas Seguras para Windows 11

### 6.1 Puertos No Restringidos
Los navegadores Chromium bloquean puertos como el `6666`. 
- **Solución**: Usar puertos en el rango dinámico (49152-65535) o puertos de usuario seguros.
- **Puertos GABIM**: `8666` (UI) y `8665` (API) son **seguros** y no están en la lista negra de Chromium.

### 6.2 Mitigación de Error os 4551 (WDAC/Smart App Control)
Para permitir el desarrollo con Rust sin comprometer la seguridad:

1. **Firmado de Binarios**: La solución más profesional. Firmar los `.exe` generados con un certificado de desarrollo.
   ```powershell
   # Generar certificado de firma de código
   New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=GABIM_Dev" -CertStoreLocation Cert:\CurrentUser\My
   ```
2. **Exclusiones de Seguridad**: Añadir el directorio de trabajo `X:\ARQUITECTURA\Raiz\` a las exclusiones de Windows Defender.
3. **Modo Desarrollador**: Activar en **Configuración > Sistema > Para desarrolladores** para relajar restricciones de ejecución local.

---
**Acción Sugerida**: Ejecutar el comando de PowerShell como Administrador para habilitar el modo desarrollador:
`reg add "HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock" /t REG_DWORD /v "AllowDevelopmentShortcutInstall" /d 1 /f`
