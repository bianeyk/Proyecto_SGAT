# Pruebas de Factus

Ejecutar desde la raíz:

```powershell
dotnet test SGAT.Tests/SGAT.Tests.csproj -c Release
dotnet test SGAT.Tests/SGAT.Tests.csproj -c Release --collect:"XPlat Code Coverage"
```

Las pruebas usan xUnit, Moq y un `HttpMessageHandler` simulado. No necesitan
credenciales, conexión con Factus ni una base de datos. La prueba de configuración
EF construye únicamente los metadatos del modelo.

## Alcance

- Autenticación OAuth, validación de respuestas y protección de datos sensibles.
- Caché, renovación anticipada, fallback a credenciales, concurrencia y cancelación.
- Rutas, métodos, serialización, filtros y errores HTTP de facturas, notas y empresa.
- Validación de controladores, logos, roles declarados y respuestas sin contenido.
- Creación, actualización, reintento y protección de facturas electrónicas validadas.
- Cálculo local sin IVA, solicitud fiscal, persistencia de estados y respuesta MVC.
- Propiedad de entidades Factus y precisión decimal en el modelo EF.

Resultado verificado: **204 pruebas aprobadas**, sin omisiones.
Cobertura de líneas del último informe:

| Componente | Líneas |
| --- | --- |
| Servicios Factus de Infrastructure (incluye caché y proveedor) | 100 % |
| FacturasFactusController | 100 % |
| FactusAuthController | 100 % |
| EmpresasFactusController | 96 % |
| FacturaService (incluye operaciones locales) | 88 % |

Los informes Cobertura se generan en `TestResults/` y no se versionan.
La cobertura de líneas no implica cobertura de todas las combinaciones posibles.
La autorización real del pipeline HTTP, las migraciones, las vistas/JavaScript y
la aceptación de documentos por Sandbox requieren pruebas de integración o de interfaz.

## Regresiones corregidas

- Mantener viva la solicitud DELETE de notas hasta completar la autenticación y el envío.
- Construir los datos fiscales con el cliente consultado, incluso si la navegación EF
  no está cargada o aún corresponde al cliente anterior.
- Rechazar elementos JSON nulos o primitivos en pagos/items con HTTP 400.
