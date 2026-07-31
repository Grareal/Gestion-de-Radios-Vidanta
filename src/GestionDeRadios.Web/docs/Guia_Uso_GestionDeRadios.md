# Guia de uso - Gestion de Radios

Esta guia resume que puede hacer cada rol dentro de la aplicacion y para que sirve cada seccion.

## Roles

La aplicacion maneja dos roles principales para operacion interna:

- **ADMIN**: administra, consulta, edita, da seguimiento y genera reportes.
- **CAPTURISTA**: solo registra equipos o articulos. No tiene acceso a paneles, listados, reportes ni edicion.

Tambien existe la pagina publica de **Consulta de usuario**, disponible para revisar estatus por numero de colaborador.

---

## Acceso

1. Entrar a la liga de intranet de la aplicacion.
2. Seleccionar **Iniciar sesion**.
3. Capturar usuario y contrasena.
4. Segun el rol:
   - El **ADMIN** entra al panel principal.
   - El **CAPTURISTA** entra directo a la pantalla de captura.

Si el sistema pide cambio de contrasena, se debe actualizar antes de continuar.

---

## Uso como ADMIN

### Panel

El panel es la vista principal del administrador.

Permite ver un resumen general de la operacion:

- Total de registros por anio.
- Distribucion por estatus.
- Registros recientes.
- Acceso rapido a los listados principales.

Esta vista sirve para seguimiento general y supervision.

### Radios

La pestana **Radios** muestra el listado de ordenes o registros de radios.

Desde aqui el administrador puede:

- Buscar registros por serie, inventario, colaborador, numero de colaborador, departamento o folio.
- Filtrar por estatus.
- Filtrar por anio.
- Ver el detalle de un registro.
- Editar un registro existente.
- Crear un nuevo registro.

En el detalle de un radio se puede revisar:

- Informacion del radio.
- Datos del colaborador.
- Fecha y estatus.
- Observaciones o falla reportada.
- Historial de cambios de estatus.

El administrador tambien puede cambiar el estatus del registro y agregar comentarios de seguimiento.

### Accesorios

La pestana **Accesorios** muestra los registros de articulos o accesorios.

Sirve para administrar entregas o recuperaciones como:

- Audifonos.
- Baterias.
- Antenas.
- Cargadores.
- Otros articulos relacionados.

Desde esta seccion el administrador puede:

- Crear registros de accesorios.
- Buscar por articulo, colaborador, numero de colaborador o departamento.
- Filtrar por anio.
- Editar registros existentes.
- Revisar el estatus del accesorio.

### Reportes

La pestana **Reportes** permite consultar informacion consolidada.

El administrador puede:

- Filtrar por anio.
- Filtrar por rango de fechas.
- Filtrar por estatus.
- Filtrar por grupo.
- Filtrar por departamento.
- Buscar por serie, colaborador o numero de colaborador.
- Exportar informacion a Excel.

Esta seccion sirve para seguimiento administrativo, auditorias y entrega de informacion.

### Usuarios

La pestana **Usuarios** solo esta disponible para administradores.

Permite:

- Crear usuarios nuevos.
- Asignar rol.
- Activar o desactivar usuarios.
- Restablecer contrasenas temporales.
- Cambiar datos basicos del usuario.

Roles disponibles:

- **ADMIN**: acceso completo.
- **CAPTURISTA**: solo captura.
- **CONSULTA**: acceso limitado segun configuracion.

---

## Uso como CAPTURISTA

El capturista tiene una interfaz simplificada para trabajar en tableta o pantalla chica.

Al iniciar sesion entra directo a **Captura**.

No ve:

- Panel.
- Listado de radios.
- Accesorios.
- Reportes.
- Usuarios.
- Edicion de registros.

### Captura

La pantalla de captura esta organizada en tres pasos:

### 1. Colaborador

Primero se captura o busca el numero de colaborador.

Al presionar **Buscar**, el sistema consulta la informacion de RH y llena:

- Nombre.
- Departamento.
- Puesto.

Tambien permite capturar manualmente:

- Correo.
- Extension.

Estos datos se conservan despues de guardar para poder registrar varios dispositivos al mismo colaborador sin volver a buscarlo.

### 2. Tipo de registro

El capturista puede elegir entre:

- **Radio**
- **Articulo**

#### Radio

Para registrar un radio se capturan datos como:

- Serie.
- ID / Inventario.
- Marca.
- Modelo.
- Canal.

Debe capturarse al menos la serie o el ID/inventario.

#### Articulo

Para registrar un articulo o accesorio se capturan datos como:

- Cantidad.
- Articulo.
- Tipo / Modelo.
- Marca.
- Modelo del radio.
- Si se debe recuperar: SI, NO o N/A.

Esta opcion sirve para registrar accesorios sin entrar al modulo administrativo de accesorios.

### 3. Servicio

En esta seccion se captura:

- Fecha.
- Observaciones o falla.

Para capturista, el estatus queda automaticamente como **PENDIENTE**. El capturista no puede cambiar el estatus.

### Guardar y continuar

Al presionar **Guardar y continuar**:

- Se guarda el radio o articulo.
- Se genera el folio correspondiente.
- Se conserva el colaborador en pantalla.
- La captura queda lista para agregar otro dispositivo del mismo colaborador.

Para capturar otro colaborador, se puede limpiar o cambiar el numero de colaborador y buscar de nuevo.

---

## Consulta de usuario

La opcion **Consulta de usuario** permite consultar el estatus de registros por numero de colaborador.

Esta pagina es publica dentro de la aplicacion y no requiere rol administrativo.

El usuario captura su numero de colaborador y el sistema muestra los registros visibles para consulta, junto con su estatus.

---

## Flujo recomendado

### Para capturista

1. Iniciar sesion.
2. Buscar colaborador por numero.
3. Elegir si el registro es Radio o Articulo.
4. Capturar datos del dispositivo.
5. Agregar observaciones si aplica.
6. Presionar **Guardar y continuar**.
7. Repetir para mas dispositivos del mismo colaborador.

### Para administrador

1. Revisar el panel.
2. Consultar registros en Radios o Accesorios.
3. Abrir detalle de registros que requieran seguimiento.
4. Editar informacion o cambiar estatus cuando aplique.
5. Usar Reportes para revisar avances o exportar informacion.
6. Administrar usuarios cuando sea necesario.

---

## Notas importantes

- El capturista no puede editar registros una vez guardados.
- El administrador es quien da seguimiento, corrige y cambia estatus.
- La base principal de la aplicacion es **TiApps**.
- La base **Moper** se usa solo para consulta de datos de colaboradores.
- Si la busqueda de colaborador no encuentra datos, se puede capturar manualmente.
- Si se cambia la configuracion de IIS o base de datos, se debe reciclar el Application Pool.

