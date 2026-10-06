# Motio — MVP Completo

Aplicación nativa de iOS para organizar y dar seguimiento inteligente al mantenimiento de autos, motos y vehículos en general. Cuenta con backend en ASP.NET Core (.NET 10), persistencia en PostgreSQL y arquitectura limpia en ambas plataformas.

---

## Estado del Proyecto: Fases 1 a 6 Completadas ✅

1. **Fase 1: Cuenta y Primer Vehículo**:
   - Registro, inicio de sesión, renovación rotativa de sesión (JWT + Refresh Token en Keychain) y cierre de sesión.
   - Onboarding guiado en pasos con persistencia de borrador local.
   - Creación de vehículo, odómetro inicial y vista de Garage.
2. **Fase 2: Kilometraje**:
   - Registro de lecturas con validación de orden cronológico y consistencia del odómetro (rechazo de lecturas decrecientes con transacciones serializables).
   - Historial completo de kilometraje.
3. **Fase 3: Mantenimiento Completo**:
   - Registro de mantenimientos con comprobantes, notas, taller, costo y detalles de fluidos/aceite.
   - Cálculo determinístico de próximos servicios por kilometraje o fecha (con soporte para años bisiestos y fin de mes).
   - Dashboard de salud del vehículo calculado por el backend.
4. **Fase 4: Garage y Seguimiento Global**:
   - Edición y eliminación de vehículos con limpieza en cascada.
   - Filtro de vehículos en garage.
   - Lista global de mantenimientos programados ordenada por urgencia relativa.
   - **Configuración independiente de planes** (`PUT /api/vehicles/{id}/schedule/{maintenanceTypeId}`): permite configurar o ajustar intervalos de mantenimiento directamente sin requerir registrar un servicio previo.
5. **Fase 5: Adjuntos, Gastos y Recordatorios**:
   - Soporte para fotos de vehículos (subida, descarga y eliminación).
   - Resumen analítico de gastos por período y categoría con gráficos en Swift Charts.
   - Notificaciones locales integradas con sincronización proactiva de recordatorios al actualizar kilometraje o planes.
6. **Fase 6: Validación y Calidad**:
   - 24 tests de dominio (incluyendo umbrales exactos de vencimiento, cálculos en años bisiestos y evaluación de urgencia).
   - 13 tests de integración de API (verificando ciclo de vida, aislamiento estricto entre usuarios, persistencia en PostgreSQL real y concurrencia).
   - Suite completa de tests unitarios y de interfaz en iOS.

---

## Ejecución Local

### 1. Iniciar Base de Datos y Backend

```sh
# Configurar variables de entorno y base de datos
sh scripts/setup-local.sh
docker compose --env-file .env -f infra/compose.yaml up -d db

# Ejecutar la API en .NET 10
sh scripts/run-api.sh
```

- API Base: `http://127.0.0.1:5080/api`
- Documentación Swagger UI: `http://127.0.0.1:5080/swagger`
- Contrato OpenAPI: `http://127.0.0.1:5080/openapi/v1.json`

### 2. Ejecutar la App en iOS

Abre `ios/Motio.xcodeproj` en Xcode, selecciona el esquema **Motio** y el simulador de iPhone deseado.

---

## Pruebas Automatizadas

```sh
# Ejecutar suite de pruebas de Backend (.NET 10 + PostgreSQL)
sh scripts/test-backend.sh

# Ejecutar pruebas unitarias de iOS
xcodebuild test -project ios/Motio.xcodeproj -scheme Motio -destination 'platform=iOS Simulator,name=iPhone 15' -only-testing:MotioTests CODE_SIGNING_ALLOWED=NO
```
