# Unidades y Productos — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> **Verificación adaptada:** Este proyecto WinForms/Telerik NO tiene pruebas unitarias; igual que el plan de scaffold previo, la verificación de cada tarea es **`dotnet build -c Debug` con 0 errores** (+ captura visual donde aplique), NO unit tests. Cada tarea "falla" si el build falla.

**Goal:** Replicar los catálogos Unidades (recurso 2) y Productos (recurso 7, pestañas Datos+Imagen) en `Gouda2026WF`, reutilizando el patrón existente.

**Architecture:** Capa de datos síncrona en `Catalogos.vb` (SPs sobre SQL Server); pantallas como `ucModulo` (caché MRU + Cerrar + permisos/bloqueo); lookups con `frmLookup` genérico; chips con `ChipsPermisos`; mayúsculas con `Mayus`. Unidades clona el patrón de `ucFamilias.vb`; Productos usa `RadPageView` (2 pestañas) y replica el estilo de lookups/imagen de `ucConfiguracion.vb`.

**Tech Stack:** VB.NET, .NET 8 (net8.0-windows), Telerik UI for WinForms, Microsoft.Data.SqlClient, SQL Server (BD Gouda02W).

## Global Constraints

- Build: `dotnet build C:\PROYECTO_QIVS\Gouda2026WF.sln -c Debug` → 0 errores (SDK 8.0.422 fijado en global.json).
- Cadena de conexión y patrón de acceso: `Db.ConnectionString` + Microsoft.Data.SqlClient (igual que `Catalogos.vb`/`Admin.vb`).
- Controles interactivos = Telerik (RadButton, RadTextBox, RadGridView, RadDropDownList, RadCheckBox, RadDateTimePicker, RadPageView); layout/decoración con Panel/Label/PictureBox.
- RadButton NO renderiza emojis → solo texto.
- Fechas en RadDateTimePicker: `Format=Custom, CustomFormat="dd/MM/yyyy"`.
- Campos de texto de captura: registrarlos con `Mayus.Registrar(txt)`.
- Antes de cada build: matar instancias colgadas (`Get-Process Gouda2026WF | Stop-Process -Force`) para evitar bloqueo del exe.
- Ejecutar en una rama de trabajo (no `master`); commits por tarea.
- Recursos: Unidades = 2, Productos = 7.

---

### Task 1: Capa de datos — Unidades (sp_Unidades)

**Files:**
- Modify: `C:\PROYECTO_QIVS\Gouda2026WF\Catalogos.vb`

**Interfaces:**
- Consumes: `Db.ConnectionString`.
- Produces:
  - `Public Class Unidad { Id_Unidad As Integer, N_UnidadAbr As String, N_Unidad As String, Decimales As Integer }`
  - `ListarUnidades(Optional q As String=Nothing) As List(Of Unidad)`  — sp_Unidades op0 (`@q`)
  - `ObtenerUnidad(id As Integer) As Unidad`  — op1 (`@ID_Unidad`)
  - `CrearUnidad(u As Unidad) As Integer`  — op2 (`@N_UnidadAbr, @N_Unidad, @Decimales`) → nuevo Id
  - `ActualizarUnidad(u As Unidad) As Boolean`  — op3 (`@ID_Unidad, @N_UnidadAbr, @N_Unidad, @Decimales`) → afectadas>0
  - `EliminarUnidad(id As Integer) As Boolean`  — op4 (`@ID_Unidad`) → resultado=1

  Nota: columnas del SP op0/op1: `ID_Unidad, N_UnidadAbr, N_Unidad, Decimales`. El parámetro de operación es `@operacion SqlDbType.SmallInt`. Mapear la propiedad `Id_Unidad` desde la columna `ID_Unidad`.

- [ ] **Step 1: Agregar la clase `Unidad` y los 5 métodos a `Catalogos.vb`**, siguiendo exactamente el estilo de las funciones de Familias ya presentes en ese archivo (mismo `Using`/`SqlCommand`/`@operacion SmallInt`). Usar `cmd.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = CShort(op)`. Para op0 pasar `@q` como `DBNull` si vacío. Para op2 usar `ExecuteScalar`→Int; op3/op4 `ExecuteScalar`→Int.

- [ ] **Step 2: Matar instancias y compilar**

```powershell
Get-Process Gouda2026WF -ErrorAction SilentlyContinue | Stop-Process -Force
```
Run: `dotnet build C:\PROYECTO_QIVS\Gouda2026WF.sln -c Debug`
Expected: `Compilación correcta. 0 Errores`.

- [ ] **Step 3: Commit**

```bash
git add Gouda2026WF/Catalogos.vb
git commit -m "feat(datos): Unidades CRUD via sp_Unidades"
```

---

### Task 2: Pantalla ucUnidades (recurso 2) + cableado

**Files:**
- Create: `C:\PROYECTO_QIVS\Gouda2026WF\ucUnidades.vb`
- Modify: `C:\PROYECTO_QIVS\Gouda2026WF\frmPrincipal.vb` (método `CrearModulo`)

**Interfaces:**
- Consumes: `Catalogos.ListarUnidades/ObtenerUnidad/CrearUnidad/ActualizarUnidad/EliminarUnidad`, `Seguridad.GetPermisos/CheckBloqueo/AdquirirBloqueo/LiberarTodosBloqueos`, `frmLookup`, `ChipsPermisos`, `Mayus.Registrar`, `ucModulo`.
- Produces: `Public Class ucUnidades : Inherits ucModulo` (cableada en `frmPrincipal.CrearModulo` para `"/catalogos/unidades"`).

- [ ] **Step 1: Crear `ucUnidades.vb` clonando `ucFamilias.vb`** (es el template exacto del patrón: toolbar Releer/Buscar/|/Nuevo/Editar/Eliminar/|/Cerrar + `ChipsPermisos` + lblBadge; pestaña; form; estado vacío; permisos+bloqueo en `Seguridad`; `Mayus.Registrar` en `Caja`). Diferencias respecto a Familias:
  - `Const RECURSO = 2`.
  - Tab/título: "Datos de Unidad".
  - Datos: clase `Unidad`; lista `_unidades`; campos del form: **ID** (readonly, "Auto" en alta), **Abreviatura** (`N_UnidadAbr`, maxlength corto), **Nombre** (`N_Unidad`), **Decimales** (numérico, default 2).
  - CRUD: `ListarUnidades` / `CrearUnidad(New Unidad With {...})` / `ActualizarUnidad` / `EliminarUnidad`. Validación en guardar: Abreviatura y Nombre requeridos; Decimales parse `Integer.TryParse` (default 2).
  - Bloqueo: `SeleccionarRegistro(_unidades(_idx).Id_Unidad)` (igual que Familias con Id_Familia).
  - Buscar: `New frmLookup("Seleccionar unidad", _unidades, {("Id_Unidad","#",60),("N_UnidadAbr","Abrev.",90),("N_Unidad","Nombre",0)}, "Id_Unidad", If(_idx>=0,_unidades(_idx).Id_Unidad,0))`.

- [ ] **Step 2: Cablear en `frmPrincipal.CrearModulo`** — agregar caso:
```vb
            Case "/catalogos/unidades"
                Return New ucUnidades()
```
(insertar junto a los demás `Case "/catalogos/..."`).

- [ ] **Step 3: Matar instancias y compilar**
Run: `dotnet build C:\PROYECTO_QIVS\Gouda2026WF.sln -c Debug`  → `0 Errores`.

- [ ] **Step 4: Captura visual (estado vacío, sin datos)** — agregar temporalmente en `Program.vb` un branch `--unidades` (demo user, host `ucUnidades` en RadForm), compilar, capturar con PrintWindow, verificar toolbar + tab "Datos de Unidad" + estado vacío + chips a la derecha. Quitar el branch y recompilar.

- [ ] **Step 5: Commit**
```bash
git add Gouda2026WF/ucUnidades.vb Gouda2026WF/frmPrincipal.vb
git commit -m "feat(ui): pantalla Unidades (recurso 2)"
```

---

### Task 3: Capa de datos — Productos + lookups IVA/IEPS + Imagen

**Files:**
- Modify: `C:\PROYECTO_QIVS\Gouda2026WF\Catalogos.vb`

**Interfaces:**
- Consumes: `Db.ConnectionString`.
- Produces:
  - `Public Class Producto` con: `Id_Producto:Integer, C_Producto:String, N_Producto:String, Id_Familia:Integer, N_Familia:String, Id_IvaVenta:Integer, N_IvaVenta:String, Id_IvaCompra:Integer, Id_Unidad_Inv:Integer, N_UnidadAbr:String, Id_Unidad_Costo:Integer, PrecioVenta:Decimal, Descuento:Decimal, PrecioCompra:Decimal, PesoProm:Decimal, VarPeso:Decimal, Id_IEPS:Integer, DesActivo:Boolean, Almacenable:Boolean, LotesInv:Boolean, Ped_Numero:String, Ped_Fecha:Date, Ped_Aduana:String`.
  - `Public Class TablaIva { Id_Iva:Integer, P_Iva:Decimal, N_Iva:String }`
  - `Public Class TablaIeps { Id_IEPS:Integer, P_IEPS:Decimal, N_IEPS:String }`
  - `Public Class ProductoApp { Id_Producto:Integer, Caracteristicas:String, ImagenGR As Byte() }`
  - `ListarProductos(Optional q As String=Nothing) As List(Of Producto)` — `sp_Productos` op0, params `@operacion=0, @soloActivos=0, @idFamilia=0, @q, @limit=0`. Columnas de display: `N_Familia, N_IvaVenta, N_UnidadAbr`.
  - `ObtenerProducto(id As Integer) As Producto` — op1 (`@Id_Producto`).
  - `CrearProducto(p As Producto) As Integer` — op2, params: `@C_Producto,@N_Producto,@Id_Familia,@Id_IvaVenta,@Id_IvaCompra,@Id_Unidad_Inv,@Id_Unidad_Costo,@PrecioVenta,@Descuento,@PrecioCompra,@PesoProm,@VarPeso,@Id_IEPS,@DesActivo,@Almacenable,@LotesInv,@Ped_Numero,@Ped_Fecha,@Ped_Aduana` → Id.
  - `ActualizarProducto(p As Producto) As Boolean` — op3 (igual + `@Id_Producto`) → afectadas>0.
  - `EliminarProducto(id As Integer) As Boolean` — op4 (`@Id_Producto`) → resultado=1.
  - `ListarIva() As List(Of TablaIva)` — `sp_Tabla_Iva` op0 (cols `Id_Iva,P_Iva,N_Iva`).
  - `ListarIeps() As List(Of TablaIeps)` — `sp_Tabla_IEPS` op0 (cols `Id_IEPS,P_IEPS,N_IEPS`).
  - `ObtenerProductoApp(idProducto As Integer) As ProductoApp` — `sp_ProductosImg` op0/get (col `Id_Producto, Caracteristicas, ImagenGR`).
  - `GuardarProductoApp(p As ProductoApp) As Boolean` — `sp_ProductosImg` upsert (params `@Id_Producto,@Caracteristicas,@ImagenGR`). `@ImagenGR` como `SqlDbType.VarBinary` (DBNull si Nothing).

  Notas: `Id_IEPS` puede ser NULL en BD → leer con helper que devuelva 0 si DBNull; al pasar al SP, enviar `DBNull` si es 0. Decimales: leer con `Convert.ToDecimal`. `Ped_Fecha`: si NULL/1900, mantener. Verificar el nombre real del SP de imagen (`sp_ProductosImg`) y de sus parámetros antes de codificar (revisar `GoudaAPI/Services/CatalogosService.cs` líneas ~459-475 del origen).

- [ ] **Step 1: Agregar las clases y métodos a `Catalogos.vb`** siguiendo el estilo existente (helpers de lectura como en `Admin.vb`: `Str`, `Num`; agregar uno `Dec` para decimales si no existe). Usar el patrón de SP con `@operacion SmallInt`.

- [ ] **Step 2: Matar instancias y compilar** → `0 Errores`.

- [ ] **Step 3: Commit**
```bash
git add Gouda2026WF/Catalogos.vb
git commit -m "feat(datos): Productos CRUD + IVA/IEPS + imagen (sp_Productos/sp_ProductosImg)"
```

---

### Task 4: Pantalla ucProductos (recurso 7, pestañas Datos + Imagen) + cableado

**Files:**
- Create: `C:\PROYECTO_QIVS\Gouda2026WF\ucProductos.vb`
- Modify: `C:\PROYECTO_QIVS\Gouda2026WF\frmPrincipal.vb` (`CrearModulo`)

**Interfaces:**
- Consumes: `Catalogos.*` (Task 3), `ListarFamilias`, `ListarUnidades`, `Seguridad.*`, `frmLookup`, `ChipsPermisos`, `Mayus.Registrar`, `ucModulo`, `RadPageView`.
- Produces: `Public Class ucProductos : Inherits ucModulo` (cableada para `"/catalogos/productos"`).

- [ ] **Step 1: Crear `ucProductos.vb`** usando como template `ucConfiguracion.vb` (toolbar Buscar/Editar/Guardar/Cancelar + `ChipsPermisos` + Cerrar; `RadPageView`; estado vacío; filas "id + lookup '...' + nombre"; pestaña imagen estilo Logo). Estructura:
  - `Const RECURSO = 7`. Estado: `_prod As Producto`, `_editando`, lista cacheada para Buscar. Permisos `Seguridad.GetPermisos(uid, 7)`; bloqueo `SeleccionarRegistro(_prod.Id_Producto)`.
  - **Toolbar**: Buscar, |, Nuevo, Editar, Eliminar, (Guardar/Cancelar contextual), `ChipsPermisos`, Cerrar.
  - **Pestaña "Datos del Producto"** (panel con AutoScroll):
    - Código (`C_Producto`), Nombre (`N_Producto`) — RadTextBox + `Mayus.Registrar`.
    - Filas lookup (id readonly + botón "..." + label nombre), cada botón abre `frmLookup` con su catálogo y al elegir setea id+nombre en `_prod`:
      - Familia → `ListarFamilias()` cols `("Id_Familia","#",60),("N_Familia","Familia",0)`, keyProp `Id_Familia`.
      - Unidad Inv → `ListarUnidades()` cols `("Id_Unidad","#",60),("N_UnidadAbr","Abrev.",90),("N_Unidad","Nombre",0)`, keyProp `Id_Unidad`.
      - Unidad Costo → idem (otra fila).
      - IVA Venta → `ListarIva()` cols `("Id_Iva","#",60),("N_Iva","IVA",0)`, keyProp `Id_Iva`.
      - IVA Compra → idem.
      - IEPS → `ListarIeps()` cols `("Id_IEPS","#",60),("N_IEPS","IEPS",0)`, keyProp `Id_IEPS`.
    - Numéricos (RadTextBox, parse `Decimal.TryParse` al guardar, default 0): PrecioVenta, Descuento, PrecioCompra, PesoProm, VarPeso.
    - Checkboxes (RadCheckBox): **Almacenable**, **Lotes del fabricante** (`LotesInv`), **Inactivo** (`DesActivo`).
    - Pedimento: Número (`Ped_Numero`), **Fecha** (`Ped_Fecha`, RadDateTimePicker `dd/MM/yyyy`), Aduana (`Ped_Aduana`).
  - **Pestaña "Imagen"** (clonar la pestaña Logo de `ucConfiguracion`): PictureBox (Zoom) + RadTextBox "Características" + botones Seleccionar imagen / Guardar / Quitar. Cargar `ObtenerProductoApp(_prod.Id_Producto)` al entrar a la pestaña (`SelectedPageChanged`); Guardar = `GuardarProductoApp(New ProductoApp With {.Id_Producto=..., .Caracteristicas=..., .ImagenGR=bytes})`; Quitar = guardar con `ImagenGR=Nothing`. Límite 2 MB. Gatear por `_perm.Write`.
  - **Buscar**: `New frmLookup("Seleccionar producto", lista, {("C_Producto","Código",110),("N_Producto","Nombre",0),("N_Familia","Familia",150)}, "Id_Producto", If(_prod IsNot Nothing,_prod.Id_Producto,0))`.
  - **Guardar**: validar Código y Nombre requeridos y Familia/Unidades/IVA seleccionados (>0); volcar form→`_prod`; `CrearProducto`/`ActualizarProducto`; recargar y reposicionar.
  - **Editar/Cancelar**: togglear `_editando`; campos y botones lookup habilitados solo en edición; numéricos/checkboxes/pedimento idem.

- [ ] **Step 2: Cablear en `frmPrincipal.CrearModulo`**:
```vb
            Case "/catalogos/productos"
                Return New ucProductos()
```

- [ ] **Step 3: Matar instancias y compilar** → `0 Errores`.

- [ ] **Step 4: Captura visual** — branch temporal `--productos` en `Program.vb` (demo user), abrir en la pestaña **Imagen** (para no exponer el catálogo), verificar las 2 pestañas + toolbar + chips. Quitar branch y recompilar.

- [ ] **Step 5: Commit**
```bash
git add Gouda2026WF/ucProductos.vb Gouda2026WF/frmPrincipal.vb
git commit -m "feat(ui): pantalla Productos (recurso 7, Datos+Imagen)"
```

---

## Self-Review (cobertura del spec)

- Unidades catálogo completo → Task 1 (datos) + Task 2 (UI). ✓
- Productos pestaña Datos (CRUD + 5 lookups + flags + pedimento fecha) → Task 3 (datos) + Task 4 (UI). ✓
- Productos pestaña Imagen (PRODUCTOS_APP) → Task 3 (ObtenerProductoApp/GuardarProductoApp) + Task 4 (pestaña). ✓
- Reutilización (ChipsPermisos/Mayus/frmLookup/fecha/MRU/permisos-bloqueo) → constraints + Tasks 2 y 4. ✓
- Fuera de alcance (Clientes/Proveedores) → no hay tareas (correcto). ✓
- Verificación por `dotnet build` 0 errores + captura → cada tarea. ✓

**Riesgo conocido a confirmar en ejecución:** nombre/firma reales de `sp_ProductosImg` y sus parámetros (Task 3, Step 1 nota) — revisar el servicio del origen antes de codificar esa parte.
