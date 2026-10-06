# Arquitectura y Decisiones de Diseño — Motio MVP

Motio está construido como una solución completa que comprende un cliente nativo para iOS y un backend robusto en .NET con base de datos PostgreSQL, implementando una arquitectura limpia y desacoplada en todas sus capas.

---

## 1. Arquitectura del Cliente (iOS)

- **Tecnologías**: Swift 6 (concurrencia estricta `complete`), SwiftUI, marco `Observation`, Swift Charts para visualización de gastos y `PhotosUI` para carga de fotos y comprobantes.
- **Patrón**: Clean Architecture orientada a casos de uso (`VehicleUseCases`, `AuthUseCases`), desacoplada mediante protocolos de repositorio (`AuthRepository`, `VehicleRepository`) e inyección de dependencias en `AppContainer`.
- **Gestión de Estado**:
  - `SessionViewModel`: Estado global de autenticación, restaurando la sesión de forma segura y escuchando expiración de tokens.
  - `VehicleFormViewModel`: Flujo guiado de onboarding en 5 pasos (tipo, detalles y foto, kilometraje, último mantenimiento opcional y recordatorios) con persistencia local del borrador para proteger los datos ante interrupciones.
  - `VehicleDashboardViewModel`: Visualización del dashboard calculado por el servidor, acciones rápidas de kilometraje, registro de servicios, configuración de planes independientes y gestión de fotos.
  - `TrackingViewModel`: Seguimiento global de vencimientos ordenados por urgencia y visualización analítica de gastos acumulados.
- **Seguridad en Almacenamiento Local**:
  - `KeychainSessionStorage`: Almacena el refresh token y los metadatos de sesión en Keychain con nivel de protección `kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly`.

---

## 2. Arquitectura del Backend (.NET 10)

Estructurado en cuatro proyectos siguiendo principios de Clean Architecture:

1. **`VehicleCare.Domain`**:
   - Entidades puras: `User`, `Vehicle`, `VehicleMileage`, `MaintenanceRecord`, `MaintenanceSchedule`, `Expense`, `Document`.
   - Servicios de Dominio: `MaintenanceCalculator` (lógica determinística de cálculo de vencimientos por kilometraje, tiempo en meses, manejo de años bisiestos y ordenamiento por urgencia).
   - Catálogo base: `MaintenanceCatalog` con los tipos de servicio preconfigurados y soporte de detalles de aceite.
2. **`VehicleCare.Application`**:
   - Casos de uso de negocio: `VehicleService`, `VehicleCareService`, `DocumentService`, `AuthService`.
   - Validación declarativa mediante `FluentValidation` (`UpdateVehicleValidator`, `AddMileageValidator`, `CreateMaintenanceValidator`, `ConfigureScheduleValidator`).
   - Contratos DTO y abstracciones de almacenamiento (`IDocumentStorage`).
3. **`VehicleCare.Infrastructure`**:
   - Persistencia con Entity Framework Core 10 y PostgreSQL (Npgsql).
   - Transacciones serializables (`IsolationLevel.Serializable`) con bloqueo pesimista `FOR UPDATE` para garantizar la monotonicidad del kilometraje y prevenir condiciones de carrera concurrentes.
   - Almacenamiento seguro de archivos locales (`LocalDocumentStorage`).
4. **`VehicleCare.Api`**:
   - Controladores REST (`AuthController`, `VehiclesController`, `TrackingController`, `DocumentsController`).
   - Autenticación JWT Bearer con rotación estricta de tokens y revocación inmediata.
   - Manejo centralizado de excepciones con `ProblemDetails` (RFC 7807) sin filtración de detalles internos.
   - Documentación OpenAPI interactiva servida en `/openapi/v1.json`.

---

## 3. Modelo de Dominio y Persistencia

```
User (1) ───< Vehicle (N) ───< VehicleMileage (N)
                    │
                    ├───< MaintenanceSchedule (N)
                    │           │
                    │           └─── (opcional) Source MaintenanceRecord
                    │
                    └───< MaintenanceRecord (N) ─── (1) Expense
                                │
                                └───< Document (N)
```

- **Aislamiento Multi-inquilino estricto**: Cada consulta y mutación valida la pertenencia del recurso al `ownerId` extraído del claim `sub` del token JWT verificado criptográficamente.
- **Cálculo Dinámico**: Los estados de salud (`UpToDate`, `DueSoon`, `Overdue`, `Unknown`) no se guardan como columnas estáticas en la base de datos; se evalúan en tiempo real cruzando la última lectura del odómetro y la fecha actual en la zona horaria del usuario.
