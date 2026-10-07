---
name: restart-backend
description: >-
  Reinicia de forma limpia y segura el backend ASP.NET Core de Motio (.NET 10)
  cuando se han realizado modificaciones en el código de backend, compilando los
  cambios y verificando que el servidor quede escuchando en http://127.0.0.1:5080.
---

# Procedimiento de Reinicio del Backend de Motio

Utiliza este procedimiento cuando se hayan realizado cambios en archivos de `backend/`.

## Pasos de Ejecución

1. **Compilar el proyecto API**:
   ```bash
   dotnet build backend/src/VehicleCare.Api
   ```

2. **Detener la instancia anterior**:
   - Identificar si hay una tarea en segundo plano ejecutando `sh scripts/run-api.sh` o `dotnet run`.
   - Cancelar la tarea usando `manage_task` con `Action: kill`.
   - Si un proceso externo ocupa el puerto `5080`, terminarlo:
     ```bash
     lsof -ti:5080 | xargs kill -9 2>/dev/null || true
     ```

3. **Verificar estado de PostgreSQL**:
   - Confirmar que el contenedor de Docker esté activo:
     ```bash
     docker ps --filter "name=motio-db"
     ```
   - Si no está corriendo, levantarlo:
     ```bash
     docker compose -f infra/docker-compose.yml up -d db
     ```

4. **Levantar el backend**:
   - Ejecutar en segundo plano con `IsDaemon: true`:
     ```bash
     sh scripts/run-api.sh
     ```

5. **Verificar disponibilidad**:
   - Usar `manage_task` con `Action: status` para verificar los logs del proceso.
   - Confirmar que aparezca la línea:
     `Now listening on: http://127.0.0.1:5080`
