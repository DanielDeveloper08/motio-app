# Validación de la fase 1

Verificado el 5 de octubre de 2026 en este workspace.

## Resultado

- Backend .NET 10 compilado sin errores ni warnings.
- 5 pruebas de dominio/validación: aprobadas.
- 8 pruebas de integración HTTP con PostgreSQL real: aprobadas.
- App iOS compilada en Debug y Release para simulador, target mínimo iOS 26.
- 7 pruebas unitarias Swift: aprobadas, incluida persistencia real en Keychain.
- 1 prueba de interfaz end-to-end: aprobada en iPhone 17 Pro, iOS 26.2.
- OpenAPI 3.1.1 y Swagger responden; los endpoints protegidos declaran Bearer.
- Revisión visual de garage en claro y oscuro, además de bienvenida y alta.

## Recorrido de interfaz verificado

Bienvenida → beneficios → registro de cuenta real en la API → tipo de vehículo → Mazda CX-5 → 42.350 km → guardar → visualizar en garage → terminar/reabrir proceso → recuperar vehículo → cerrar sesión → login → recuperar vehículo.

La prueba mantiene una cuenta sintética `ios-<UUID>@motio.test` en la base local. No se precargan fixtures en el garage de la aplicación.

## Casos de integración

Persistencia entre sesiones; aislamiento entre propietarios; acceso anónimo rechazado; datos desconocidos como null; validación sin escrituras parciales; creación concurrente idempotente; rotación/revocación de refresh tokens; solo una renovación concurrente aceptada; correo duplicado y contraseña incorrecta rechazados.

## Correcciones durante la verificación

- Actualización de dependencias para corregir el aviso de seguridad de Microsoft.OpenApi.
- Separación de previews/fixtures de la compilación Release.
- Firma ad hoc del simulador para permitir Keychain real.
- Ajuste del contenido de contraseña solo en simulador, por el overlay nativo de contraseñas fuertes sin iCloud.
- Manejo del diálogo nativo de guardar contraseña en la automatización.
- Acción del formulario separada del ScrollView y espera de controles interactuables después de transiciones del sistema.
- Fondo de bienvenida extendido correctamente a todas las áreas seguras.

Xcode emite el aviso informativo «Metadata extraction skipped. No AppIntents.framework dependency found». Esta fase no implementa App Intents. No hay errores de compilación, pruebas pendientes por fallo ni warnings del código Swift.

No se ha validado un dispositivo físico, un archive para App Store ni un despliegue público. Las funciones de mantenimiento pertenecen a fases posteriores y no están incluidas en estos resultados.

## Evidencias

- `docs/previews/garage-light.png`
- `docs/previews/garage-dark.png`
- Logs locales y resultados `.xcresult` en `artifacts/` y `.build/DerivedData/Logs/Test/` (ignorados por Git).
- Las instrucciones reproducibles están en `README.md`.
