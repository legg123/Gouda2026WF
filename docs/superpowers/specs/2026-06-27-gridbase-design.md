# GridBase (helper) + migración de grids — Diseño

**Fecha:** 2026-06-27
**Proyecto:** C:\PROYECTO_QIVS\Gouda2026WF (VB.NET / WinForms / Telerik)
**Equivalente en el origen:** `gouda-web/src/components/KendoGrid.vue` (componente base reutilizado por ~17 vistas).

## Objetivo

Eliminar la duplicación de configuración de `RadGridView` que hoy se repite inline
en 6 lugares, centralizándola en un único helper, sin cambiar el comportamiento
visible de ninguna pantalla. Es un **refactor puro** (no agrega features).

## Decisiones acordadas

- **Arquitectura: helper module** (no herencia). Cada grid sigue siendo
  `New RadGridView` y se configura en una línea con `GridBase.Configurar(g, …)`.
  Motivo: cambio mínimo y de bajo riesgo; no altera tipos, wiring del diseñador
  ni el tema de Telerik; admite overrides puntuales.
- **Alcance: los 6 grids ahora** (incluida la matriz editable de ucUsuarios).

## Componente: `GridBase.vb`

Módulo nuevo, sin estado, en `C:\PROYECTO_QIVS\Gouda2026WF\GridBase.vb`.

### `Configurar`

```vb
Public Sub Configurar(g As RadGridView,
                      Optional editable As Boolean = False,
                      Optional filtro As Boolean = False,
                      Optional dock As Boolean = True,
                      Optional tooltips As Boolean = True)
```

Aplica el estándar repetido hoy en los 6 grids:

- `g.AutoGenerateColumns = False`
- `g.MultiSelect = False`
- `g.ReadOnly = Not editable`
- `g.ShowGroupPanel = False`
- `g.EnableFiltering = filtro`
- `g.MasterTemplate.AllowAddNewRow = False`
- `g.MasterTemplate.ShowRowHeaderColumn = False`
- `g.SelectionMode = GridViewSelectionMode.FullRowSelect`
- `g.AutoSizeColumnsMode = GridViewAutoSizeColumnsMode.Fill`
- Si `dock` ⇒ `g.Dock = DockStyle.Fill`
- Si `tooltips` ⇒ engancha el tooltip de celda truncada (ver abajo)

### Tooltip de celda truncada

Cuando el texto de una celda no cabe en su ancho, al pasar el mouse se muestra
el **valor completo** como tooltip. Comportamiento global aportado por el grid
base (Telerik UI for WinForms 2026.2.520).

Implementación:

- En `Configurar` (si `tooltips`): `AddHandler g.CellToolTipTextNeeded, AddressOf OnCellToolTip`.
- Handler `OnCellToolTip(sender As Object, e As ToolTipTextNeededEventArgs)`:
  - El `sender` es el elemento visual de la celda (`GridDataCellElement`).
    Sólo se procesan celdas de datos (se ignoran header, filtro, group, etc.).
  - Se compara el ancho del texto renderizado
    (`TextRenderer.MeasureText(cell.Text, cell.Font)`) contra el ancho disponible
    de la celda (`cell.Size.Width` menos el padding). Si el texto excede el ancho
    ⇒ `e.ToolTipText = <valor formateado completo de la celda>`; en caso contrario
    se deja vacío (sin tooltip cuando el dato ya se ve completo).
- Sólo lectura de propiedades del elemento; no altera datos ni selección.

### Builders de columna

Devuelven la columna ya configurada (hoy duplicados/locales):

```vb
Public Function ColTxt(field As String, header As String,
                       Optional width As Integer = 0,
                       Optional ro As Boolean = True) As GridViewTextBoxColumn
Public Function ColDec(field As String, header As String,
                       Optional width As Integer = 110,
                       Optional decimales As Integer = 2,
                       Optional ro As Boolean = True) As GridViewDecimalColumn
Public Function ColFecha(field As String, header As String,
                         Optional width As Integer = 110,
                         Optional hora As Boolean = False,
                         Optional ro As Boolean = True) As GridViewDateTimeColumn
Public Function ColCheck(field As String, header As String,
                         Optional width As Integer = 36) As GridViewCheckBoxColumn
```

Reglas:
- `width = 0` ⇒ la columna se reparte con `AutoSizeColumnsMode.Fill`.
- `width > 0` ⇒ ancho fijo con `MinWidth = Math.Min(width, 60)` (igual que el helper
  `ColTxt` actual de ucProductos), salvo que el llamador fije un MinWidth mayor.
- `ColDec` ⇒ `FormatString = "{0:N" & decimales & "}"`, alineación derecha.
- `ColFecha` ⇒ `FormatString = "{0:dd/MM/yyyy}"` o `"{0:dd/MM/yyyy HH:mm}"` si `hora`.

## Migración (7 grids en 6 archivos)

| Archivo | Grid | Override | Nota |
|---|---|---|---|
| ucProductos.vb | gridPC (Clientes) | `editable:=True` | checkbox `Marcado`; usa `ColTxt/ColDec/ColFecha/ColCheck` del módulo; conserva ancho 400/MinWidth 320 en `N_Cliente` |
| ucProductos.vb | gridPP (Proveedores) | — | solo lectura |
| ucAuditoria.vb | grid | — | solo lectura |
| frmLookup.vb | grid | — | solo lectura; no se toca su lógica de filtro/selección |
| frmLookupFamilias.vb | grid | `filtro:=False` | ya desactivaba filtrado |
| frmLookupProductos.vb | grid | — | solo lectura |
| ucUsuarios.vb | gridMatriz | `editable:=True` | conserva su lógica de `col.ReadOnly` por columna (checkbox editable, resto no) |

Cada pantalla baja de ~7 líneas de setup a 1 línea `GridBase.Configurar(g, …)`.
El builder local `ColTxt` de ucProductos se elimina y se usan los del módulo.

## Qué NO cambia

- Comportamiento visible idéntico (mismas props, mismos formatos de fecha/decimal),
  **salvo** la nueva mejora global de tooltip en celdas truncadas, que se aplica a
  todos los grids migrados por venir del grid base.
- Columnas específicas, eventos (`CurrentRowChanged`, `CellValueChanged`, etc.) y
  anchos especiales se mantienen tal cual.
- La lógica de cada pantalla (permisos, bloqueo, carga de datos) no se altera.

## Verificación

- `dotnet build Gouda2026WF.sln -c Debug` ⇒ 0 errores tras cada archivo migrado.
- Revisión manual de que cada grid conserva sus columnas, orden y anchos.
- Verificar el tooltip: en una celda con texto recortado (p. ej. Cliente largo)
  el tooltip muestra el valor completo; en una celda que cabe, no aparece tooltip.
- Precedente del proyecto: verificación por build (no hay suite de tests).

## Orden de implementación sugerido

1. Crear `GridBase.vb` (Configurar + 4 builders). Build.
2. Migrar ucProductos (gridPC + gridPP) — el caso más rico, valida todos los builders. Build.
3. Migrar los 3 `frmLookup*`. Build.
4. Migrar ucAuditoria. Build.
5. Migrar ucUsuarios (gridMatriz, editable). Build.
