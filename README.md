# Gestión de Radios

Sistema interno (TI) para gestionar radios enviados a reparación/baja: registro, seguimiento de estatus, dashboard, consulta de usuarios y (a futuro) notificaciones por correo.

## Estructura
- `db/*.sql` — esquema y datos iniciales de la base **GestionDeRadios**.
- `db/import/import_excel.py` — importador del histórico (Excel → base).
- `src/GestionDeRadios.Web/` — aplicación ASP.NET Core Razor Pages (.NET 8).

## Configuración (importante)
Las credenciales **no** se versionan. `appsettings.json` trae solo *placeholders*.
Para correr en local crea `src/GestionDeRadios.Web/appsettings.Development.json`
(ya ignorado por git) con las cadenas de conexión reales:
```json
{
  "ConnectionStrings": {
    "AppDb": "Server=SERVIDOR\\INSTANCIA,1433;Database=GestionDeRadios;User Id=USUARIO;Password=****;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True",
    "Empleados": "Server=IP_ORIGEN_RH,1433;Database=Moper;User Id=USUARIO_RH;Password=****;Encrypt=False;TrustServerCertificate=True"
  }
}
```
En el servidor (IIS/Producción) define las mismas cadenas vía `appsettings.Production.json`
o variables de entorno (`ConnectionStrings__AppDb`, `ConnectionStrings__Empleados`).

- La base **AppDb** (`GestionDeRadios`) es donde escribe la aplicación.
- La base de **colaboradores** (vista `VV_SRD_EMPLEADOS_EMPRESAS`) es **SOLO LECTURA**.

## Base de datos
Recrear el esquema (sustituye servidor/usuario/contraseña):
```
sqlcmd -S "SERVIDOR\INSTANCIA,1433" -U USUARIO -P "****" -I -i db/01_schema.sql
sqlcmd -S "SERVIDOR\INSTANCIA,1433" -U USUARIO -P "****" -I -i db/02_seed.sql
sqlcmd -S "SERVIDOR\INSTANCIA,1433" -U USUARIO -P "****" -I -i db/03_import_prep.sql
sqlcmd -S "SERVIDOR\INSTANCIA,1433" -U USUARIO -P "****" -I -i db/04_fix_folio_unique.sql
```
Se crea un usuario administrador inicial (`admin`) que **obliga a cambiar la contraseña**
en el primer ingreso. La contraseña temporal la define quien despliega (ver `db/02_seed.sql`).

## Correr en desarrollo
```
cd src/GestionDeRadios.Web
dotnet run
```
Abrir la URL que muestra la consola (por defecto http://localhost:5199).

## Roles
- **ADMIN**: todo, incluye gestión de usuarios.
- **CAPTURISTA**: registra y edita radios/accesorios y estatus.
- **CONSULTA**: solo lectura.

Los usuarios finales consultan el estatus de sus radios en `/Consulta` con su número de colaborador (sin login).

## Importación del histórico
```
cd db/import
$env:GDR_PWD="****"        # PowerShell: contraseña del usuario SQL
python import_excel.py            # idempotente; borra lo previo con Origen='IMPORT'
python import_excel.py --force    # si ya hay registros capturados desde la app
```
Requiere el Excel origen (ruta configurable con `GDR_XLSX`). El Excel **no** se versiona
porque contiene datos personales de empleados.

## Reportes
`/Reportes/Index` — filtros por año, rango de fechas, estatus, grupo, departamento y texto; resúmenes y **exportación a Excel** (.xlsx con ClosedXML).

## Pendiente
- Publicar en IIS (instalar ASP.NET Core Hosting Bundle 8, definir puerto).
- Notificaciones por correo (tablas ya preparadas).
