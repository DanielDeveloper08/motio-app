# Contratos de la API Motio

La API implementa un diseño RESTful en JSON con nombres en `camelCase`, tipos `enum` representados como cadenas, identificadores `UUID`, fechas y horas en formato ISO 8601 y errores estructurados según RFC 7807 (Problem Details). En desarrollo, el contrato OpenAPI ejecutable se sirve en `/openapi/v1.json`.

---

## Catálogo de Endpoints

### 1. Autenticación y Cuentas (`api/auth`)

| Método | Ruta | Estado | Descripción |
|---|---|---|---|
| `POST` | `/api/auth/register` | `201 Created` | Registro de nuevo usuario (email, password, timeZone opcional). Retorna `SessionDto`. |
| `POST` | `/api/auth/login` | `200 OK` | Autenticación con credenciales. Retorna `SessionDto`. |
| `POST` | `/api/auth/refresh` | `200 OK` | Rotación de sesión mediante `refreshToken`. Revoca el token anterior. |
| `POST` | `/api/auth/logout` | `204 NoContent` | Revocación del `refreshToken`. Idempotente. |

### 2. Vehículos y Garage (`api/vehicles`)

| Método | Ruta | Estado | Descripción |
|---|---|---|---|
| `GET` | `/api/vehicles` | `200 OK` | Lista todos los vehículos del usuario autenticado. |
| `POST` | `/api/vehicles` | `201 Created` | Crea un vehículo con lectura inicial de kilometraje opcional. Idempotente por `id` de cliente. |
| `GET` | `/api/vehicles/{id}` | `200 OK` / `404` | Obtiene el detalle de un vehículo propio. |
| `PUT` | `/api/vehicles/{id}` | `200 OK` / `404` | Actualiza los datos de un vehículo existente. |
| `DELETE` | `/api/vehicles/{id}` | `204 NoContent` | Elimina el vehículo y todos sus registros, planes, documentos y foto asociados. |
| `GET` | `/api/vehicles/{id}/dashboard` | `200 OK` | Resumen de salud, estado general, coberturas, próximos servicios y resumen de gastos. |
| `POST` | `/api/vehicles/{id}/photo` | `200 OK` | Sube o reemplaza la foto del vehículo (multipart JPEG/PNG/HEIC). |
| `GET` | `/api/vehicles/{id}/photo` | `200 OK` / `404` | Descarga el archivo de foto del vehículo. |
| `DELETE` | `/api/vehicles/{id}/photo` | `200 OK` | Elimina la foto del vehículo. |

### 3. Kilometraje (`api/vehicles/{id}/mileage`)

| Método | Ruta | Estado | Descripción |
|---|---|---|---|
| `GET` | `/api/vehicles/{id}/mileage` | `200 OK` | Historial cronológico inverso de lecturas de odómetro. |
| `POST` | `/api/vehicles/{id}/mileage` | `201 Created` | Registra una nueva lectura con serializable transaction y bloqueo `FOR UPDATE`. Rechaza lecturas menores a la última registrada (`409 Conflict`). |

### 4. Mantenimiento y Planes (`api/vehicles/{id}/maintenance`, `api/vehicles/{id}/schedule`)

| Método | Ruta | Estado | Descripción |
|---|---|---|---|
| `GET` | `/api/vehicles/{id}/maintenance` | `200 OK` | Historial de servicios realizados con costos, taller y notas. |
| `POST` | `/api/vehicles/{id}/maintenance` | `201 Created` | Registra un mantenimiento realizado. Si se indican intervalos, crea o actualiza el plan correspondiente. Si el kilometraje supera el actual, actualiza el odómetro. |
| `GET` | `/api/vehicles/{id}/maintenance/{mid}` | `200 OK` | Detalle del mantenimiento con comprobantes adjuntos. |
| `GET` | `/api/vehicles/{id}/schedule` | `200 OK` | Lista de planes de mantenimiento del vehículo calculados con su estado y urgencia. |
| `PUT` | `/api/vehicles/{id}/schedule/{typeId}` | `200 OK` | **Configuración independiente de plan**: configura o ajusta los intervalos (km y/o meses) y base sin requerir registro de servicio previo. |

### 5. Documentos y Comprobantes (`api/vehicles/.../documents`, `api/documents`)

| Método | Ruta | Estado | Descripción |
|---|---|---|---|
| `POST` | `/api/vehicles/{vid}/maintenance/{mid}/documents` | `201 Created` | Sube comprobante o factura (JPEG, PNG, HEIC, PDF hasta 10 MB). |
| `GET` | `/api/documents/{id}` | `200 OK` / `404` | Descarga el documento por su identificador. Aislamiento por usuario. |
| `DELETE` | `/api/documents/{id}` | `204 NoContent` | Elimina el documento físico y su registro. |

### 6. Catálogos y Seguimiento Global (`api/maintenance-types`, `api/schedule`, `api/expenses`)

| Método | Ruta | Estado | Descripción |
|---|---|---|---|
| `GET` | `/api/maintenance-types` | `200 OK` | Catálogo de tipos de servicio disponibles (público / anónimo). |
| `GET` | `/api/schedule` | `200 OK` | Lista global de todos los mantenimientos programados de todos los vehículos del usuario, ordenados por urgencia. |
| `GET` | `/api/expenses` | `200 OK` | Lista de gastos desglosados en el rango de fechas `from` y `to`. |
| `GET` | `/api/expenses/summary` | `200 OK` | Resumen de gastos agrupados por moneda y por categoría en el período `from` a `to`. |

---

## Modelos de Datos Principales

### `VehicleDto`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "type": "car",
  "brand": "Mazda",
  "model": "CX-5",
  "year": 2022,
  "engine": "2.5 L",
  "plate": "ABC-1234",
  "nickname": "Mi auto",
  "fuelType": "gasoline",
  "acquiredOn": "2022-05-15",
  "currentMileage": {
    "mileage": 42350,
    "recordedAt": "2026-10-05T12:00:00Z"
  },
  "overallStatus": "upToDate",
  "hasPhoto": true,
  "createdAt": "2026-10-05T10:00:00Z"
}
```

### `ScheduleDto`
```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "vehicleId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "vehicleName": "Mi auto",
  "type": {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "code": "oil-change",
    "name": "Cambio de aceite",
    "symbol": "oilcan.fill",
    "supportsOilDetails": true
  },
  "status": "upToDate",
  "dueMileage": 47350,
  "dueDate": "2027-04-04",
  "remainingMileage": 5000,
  "remainingDays": 181,
  "urgency": 0.0,
  "intervalMileage": 5000,
  "intervalMonths": 6
}
```

### `ConfigureScheduleRequest`
```json
{
  "baseMileage": 42350,
  "baseDate": "2026-10-04",
  "intervalMileage": 5000,
  "intervalMonths": 6
}
```

---

## Formato de Respuestas de Error (RFC 7807)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "code": "validation_failed",
  "errors": {
    "IntervalMileage": ["Configura al menos un intervalo por kilómetros o meses."]
  },
  "traceId": "0HN123456789"
}
```
