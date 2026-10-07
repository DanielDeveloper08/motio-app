# Reglas de Desarrollo de Motio

## Backend (.NET 10 Web API)

### Reinicio Obligatorio tras Cambios en Backend
Siempre que se realicen modificaciones, adiciones o correcciones de código en cualquier archivo del backend (`backend/`):
1. **Compilar el backend**: Ejecutar `dotnet build backend/src/VehicleCare.Api` para asegurar que los nuevos binarios se generen y no existan errores de compilación.
2. **Detener el proceso anterior**: Si hay una tarea en background corriendo la API (o escuchando en el puerto `5080`), detenerla inmediatamente usando `manage_task` con `kill` o finalizando el proceso correspondiente.
3. **Volver a levantar la API**: Ejecutar `sh scripts/run-api.sh` como proceso en background (`IsDaemon: true`).
4. **Verificar disponibilidad**: Confirmar que la API esté escuchando activamente en `http://127.0.0.1:5080` antes de dar por completada la tarea.
5. **No reiniciar si solo se modificó el frontend**: Si los cambios fueron únicamente en archivos de iOS (`ios/`), no es necesario reiniciar el backend.
