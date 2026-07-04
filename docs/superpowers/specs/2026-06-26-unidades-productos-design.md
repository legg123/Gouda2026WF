# Diseño — Catálogos Unidades y Productos (fase B)

**Fecha:** 2026-06-26
**Proyecto:** Gouda2026WF (VB.NET WinForms + Telerik, `C:\PROYECTO_QIVS`)
**Origen replicado:** `C:\PROYECTO_QI\gouda-web` (Vue) → `UnidadesView.vue`, `ProductosView.vue`

## Objetivo

Replicar en el proyecto VB las pantallas de catálogo **Unidades** (recurso 2) y
**Productos** (recurso 7), aplicando el patrón ya establecido en el proyecto
(`ucModulo`, `frmLookup`, `ChipsPermisos`, `Mayus`, permisos/bloqueo, caché MRU).

### Alcance (fase B, acordado con el usuario)

- Unidades: catálogo completo.
- Productos: pestañas **"Datos del Producto"** + **"Imagen"**.
- **Fuera de alcance (fase posterior):** pestañas **Clientes** y **Proveedores**
  de Productos (relaciones que requieren su propia exploración de SPs/datos).

## Capa de datos (extender `Catalogos.vb`)

Todas las funciones son síncronas sobre `Db.ConnectionString` (Microsoft.Data.SqlClient),
igual que las existentes (Familias).

### Modelos nuevos
- `Unidad { ID_Unidad:Int, N_UnidadAbr:String, N_Unidad:String, Decimales:Int }`
- `Producto` (~22 props): `Id_Producto, C_Producto, N_Producto, Id_Familia, N_Familia,
  Id_IvaVenta, N_IvaVenta, Id_IvaCompra, Id_Unidad_Inv, N_UnidadAbr, Id_Unidad_Costo,
  PrecioVenta:Decimal, Descuento:Decimal, PrecioCompra:Decimal, PesoProm:Decimal, VarPeso:Decimal,
  Id_IEPS:Integer?, DesActivo:Boolean, Almacenable:Boolean, LotesInv:Boolean,
  Ped_Numero:String, Ped_Fecha:Date, Ped_Aduana:String }`
- `TablaIva { Id_Iva:Int, P_Iva:Decimal, N_Iva:String }`
- `TablaIeps { Id_IEPS:Int, P_IEPS:Decimal, N_IEPS:String }`
- `ProductoApp { Id_Producto:Int, Caracteristicas:String, ImagenGR:Byte() }`

### Métodos
- **Unidades** (`sp_Unidades` @operacion): `ListarUnidades(q?)` op0 · `ObtenerUnidad(id)` op1 ·
  `CrearUnidad(u)` op2→Id · `ActualizarUnidad(u)` op3→Afectadas · `EliminarUnidad(id)` op4→1/0.
  Params alta/update: `N_UnidadAbr, N_Unidad, Decimales`.
- **Productos** (`sp_Productos` @operacion): `ListarProductos(q?)` op0 (soloActivos=0, idFamilia=0, limit=0) ·
  `ObtenerProducto(id)` op1 · `CrearProducto(p)` op2→Id · `ActualizarProducto(p)` op3→Afectadas ·
  `EliminarProducto(id)` op4→1/0. Campos del SP (op2/op3): `C_Producto, N_Producto, Id_Familia,
  Id_IvaVenta, Id_IvaCompra, Id_Unidad_Inv, Id_Unidad_Costo, PrecioVenta, Descuento, PrecioCompra,
  PesoProm, VarPeso, Id_IEPS, DesActivo, Almacenable, LotesInv, Ped_Numero, Ped_Fecha, Ped_Aduana`
  (op3 agrega `Id_Producto`).
- **Lookups**: `ListarIva()` (`sp_Tabla_Iva` op0) · `ListarIeps()` (`sp_Tabla_IEPS` op0).
  Reusar `ListarUnidades`, `ListarFamilias`.
- **Imagen** (`sp_ProductosImg`): `ObtenerProductoApp(idProducto)` (get) · `GuardarProductoApp(p)` (upsert).

## UI

### `ucUnidades` (hereda `ucModulo`, recurso 2)
Clon del patrón de `ucFamilias`:
- Toolbar: Buscar, |, Nuevo, Editar, Eliminar, (Guardar/Cancelar contextual), `ChipsPermisos`, Cerrar.
- Pestaña "Datos de Unidad" + form de registro único: ID (auto/disabled), **Abreviatura** (N_UnidadAbr),
  **Nombre** (N_Unidad), **Decimales** (numérico).
- Selección por **Buscar** (`frmLookup`, columnas ID/Abreviatura/Nombre).
- Permisos + bloqueo de registro (recurso 2), igual que Familias.
- Campos de texto registrados en `Mayus`.

### `ucProductos` (hereda `ucModulo`, recurso 7)
- Toolbar igual (Buscar/Nuevo/Editar/Eliminar/Guardar + `ChipsPermisos` + Cerrar), estado de bloqueo.
- `RadPageView` con 2 pestañas:
  - **Datos del Producto**: Código (C_Producto), Nombre (N_Producto);
    **Familia / Unidad Inv / Unidad Costo / IVA Venta / IVA Compra / IEPS** como filas
    "id (readonly) + botón lookup '...' + nombre" (mismo estilo que País/Estado/Ciudad de Configuración,
    cada uno → `frmLookup` con su catálogo);
    numéricos PrecioVenta, Descuento, PrecioCompra, PesoProm, VarPeso (RadTextBox, parse `Decimal.TryParse` al guardar);
    checkboxes **Almacenable**, **Lotes del fabricante**, **Inactivo** (DesActivo);
    Pedimento: Número (Ped_Numero), **Fecha (Ped_Fecha, dd/MM/yyyy)**, Aduana (Ped_Aduana).
  - **Imagen**: PictureBox + Características (texto) + botones Seleccionar / Guardar / Quitar
    (idéntico al Logo de Configuración, usando `ProductoApp.ImagenGR`; se carga al entrar a la pestaña).
- Selección por **Buscar** (`frmLookup`, columnas Código/Nombre/Familia).
- Permisos + bloqueo (recurso 7). Campos de texto en `Mayus`.

### Integración
- Cablear en `frmPrincipal.CrearModulo`: `"/catalogos/unidades" → New ucUnidades()`,
  `"/catalogos/productos" → New ucProductos()`. Las rutas del sidebar ya existen.

## Reutilización (lo aprendido)
`ChipsPermisos`, `Mayus`, `frmLookup` (filtro general + preselección por id), formato
de fecha **dd/MM/yyyy** en RadDateTimePicker, caché MRU + botón Cerrar, permisos/bloqueo (`Seguridad.vb`).

## Manejo de errores
`Try/Catch` con `MessageBox` (igual que las pantallas existentes). Eliminar respeta el
resultado del SP (1=eliminado, 0=tiene dependencias → aviso).

## Verificación
- `dotnet build Gouda2026WF.sln -c Debug` → 0 errores.
- Capturas: Unidades en estado vacío (sin datos); Productos en pestaña **Imagen** (sin exponer
  datos del catálogo). No capturar listados con datos de producción.

## Aislamiento de componentes
- Datos: funciones puras en `Catalogos.vb` (sin estado de UI).
- `ucUnidades.vb`: módulo autocontenido (sin lookups externos salvo `frmLookup`).
- `ucProductos.vb`: módulo con `RadPageView`; cada lookup usa el `frmLookup` genérico con su catálogo.
