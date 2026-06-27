Imports System.IO
Imports Telerik.WinControls.UI

''' <summary>
''' Módulo Catálogos → Productos (recurso 7). Réplica (fase B) de ProductosView.vue:
''' pestañas "Datos del Producto" (CRUD + lookups Familia/Unidad/IVA/IEPS + flags +
''' pedimento) e "Imagen" (PRODUCTOS_APP). CRUD vía sp_Productos / sp_ProductosImg.
''' </summary>
Public Class ucProductos
    Inherits ucModulo

    Private Const RECURSO As Integer = 7

    Private _perm As New RecursoPermiso()
    Private _bloqueo As New BloqueoInfo()
    Private _registroAnterior As Integer = 0
    Private ReadOnly _tip As New ToolTip()

    Private _prod As Producto
    Private _editando, _esNuevo As Boolean
    Private _filtroFamiliaId As Integer = 0

    ' Catálogos cacheados (resolución de nombres)
    Private _ivas As New List(Of TablaIva)
    Private _iepsList As New List(Of TablaIeps)
    Private _unidades As New List(Of Unidad)

    ' Imagen
    Private _app As ProductoApp
    Private _imgPendiente As Byte()
    Private _imgPag As RadPageViewPage

    ' Controles
    Private pv As RadPageView
    Private pnlEmpty, pnlLock As Panel
    Private lblLock, lblBadge As Label
    Private _chips As ChipsPermisos
    Private btnBuscar, btnNuevo, btnEditar, btnEliminar, btnGuardar, btnCancelar As RadButton
    Private txtFiltroFam As RadTextBox
    Private btnFiltroFam As RadButton
    Private lblFiltroFam As Label

    Private txtCodigo, txtNombre As RadTextBox
    Private txtIdFamilia, txtIdUnidadInv, txtIdUnidadCosto, txtIdIvaVenta, txtIdIvaCompra, txtIdIeps As RadTextBox
    Private btnFamilia, btnUnidadInv, btnUnidadCosto, btnIvaVenta, btnIvaCompra, btnIeps As RadButton
    Private lblFamilia, lblUnidadInv, lblUnidadCosto, lblIvaVenta, lblIvaCompra, lblIeps As Label
    Private txtPVenta, txtDescuento, txtPCompra, txtPeso, txtVarPeso As RadTextBox
    Private chkAlmacenable, chkLotes, chkInactivo As RadCheckBox
    Private txtPedNumero, txtPedAduana As RadTextBox
    Private dtPedFecha As RadDateTimePicker

    Private picImagen As PictureBox
    Private txtCaract As RadTextBox
    Private btnImgSel, btnImgGuardar, btnImgQuitar As RadButton

    Public Sub New()
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(16)
        ConstruirUi()
        CargarPermisos()
        CargarCatalogos()
        ActualizarUi()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            Try
                Dim uid = AppState.Usuario?.IdUsuario
                If Not String.IsNullOrEmpty(uid) Then Seguridad.LiberarTodosBloqueos(uid)
            Catch
            End Try
        End If
        MyBase.Dispose(disposing)
    End Sub

    ' ── Armazón ──────────────────────────────────────────────────────
    Private Sub ConstruirUi()
        Dim card As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        AddHandler card.Paint, Sub(s, e) e.Graphics.DrawRectangle(Pens.Gainsboro, 0, 0, card.Width - 1, card.Height - 1)

        _status = New Label With {.Dock = DockStyle.Bottom, .Height = 24, .BackColor = Color.FromArgb(248, 249, 250),
            .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)}

        pv = New RadPageView With {.Dock = DockStyle.Fill}
        AddHandler pv.SelectedPageChanged, AddressOf Pv_SelectedPageChanged
        ConstruirPaginas()

        pnlEmpty = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        pnlEmpty.Controls.Add(New Label With {.Dock = DockStyle.Top, .Height = 90, .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 11.0F),
            .TextAlign = ContentAlignment.MiddleCenter, .Text = "Use Buscar para seleccionar un producto, o pulse Nuevo."})

        pnlLock = New Panel With {.Dock = DockStyle.Top, .Height = 30, .BackColor = Color.FromArgb(255, 248, 225), .Visible = False}
        AddHandler pnlLock.Paint, Sub(s, e) e.Graphics.DrawLine(New Pen(Color.FromArgb(255, 204, 128)), 0, pnlLock.Height - 1, pnlLock.Width, pnlLock.Height - 1)
        lblLock = New Label With {.Dock = DockStyle.Fill, .ForeColor = Color.FromArgb(230, 81, 0), .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold),
            .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)}
        pnlLock.Controls.Add(lblLock)

        Dim filtroBar = ConstruirFiltro()
        Dim toolbar = ConstruirToolbar()

        card.Controls.Add(pv)
        card.Controls.Add(pnlEmpty)
        card.Controls.Add(pnlLock)
        card.Controls.Add(filtroBar)
        card.Controls.Add(toolbar)
        card.Controls.Add(_status)
        Controls.Add(card)
    End Sub

    Private Function ConstruirFiltro() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 40, .BackColor = Color.FromArgb(248, 250, 252), .Padding = New Padding(12, 7, 12, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)
        bar.Controls.Add(New Label With {.Text = "Filtrar por familia:", .Location = New Point(0, 8), .AutoSize = True,
            .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        txtFiltroFam = New RadTextBox With {.Location = New Point(128, 4), .Size = New Size(56, 24), .ReadOnly = True, .Text = "0", .Font = New Font("Segoe UI", 9.5F)}
        bar.Controls.Add(txtFiltroFam)
        btnFiltroFam = New RadButton With {.Text = "...", .Location = New Point(190, 4), .Size = New Size(34, 26)}
        AddHandler btnFiltroFam.Click, AddressOf OnFiltroFamilia
        bar.Controls.Add(btnFiltroFam)
        lblFiltroFam = New Label With {.Location = New Point(232, 8), .Size = New Size(300, 20), .ForeColor = Navy, .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .Text = "(Todas)"}
        bar.Controls.Add(lblFiltroFam)
        Dim btnQuitar As New RadButton With {.Text = "Mostrar todas", .Location = New Point(540, 4), .Size = New Size(120, 26)}
        AddHandler btnQuitar.Click, AddressOf OnFiltroQuitar
        bar.Controls.Add(btnQuitar)
        Return bar
    End Function

    Private Function ConstruirToolbar() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Color.FromArgb(244, 246, 248), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.Transparent}
        btnBuscar = BotonTool("Buscar", Navy, AddressOf OnBuscar)
        btnNuevo = BotonTool("Nuevo", VerdeC, AddressOf OnNuevo)
        btnEditar = BotonTool("Editar", NaranjaC, AddressOf OnEditar)
        btnEliminar = BotonTool("Eliminar", RojoC, AddressOf OnEliminar)
        btnGuardar = BotonTool("Guardar", VerdeC, AddressOf OnGuardar)
        btnCancelar = BotonTool("Cancelar", RojoC, AddressOf OnCancelar)
        lblBadge = New Label With {.AutoSize = True, .ForeColor = NaranjaC, .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold), .Margin = New Padding(8, 8, 2, 2), .Visible = False}
        flow.Controls.AddRange({btnBuscar, SepTool(), btnNuevo, btnEditar, btnEliminar, btnGuardar, btnCancelar, SepTool(), BotonTool("Cerrar", RojoC, Sub() SolicitarCierre()), lblBadge})
        _chips = New ChipsPermisos()
        bar.Controls.Add(flow)
        bar.Controls.Add(_chips)
        Return bar
    End Function

    Private Sub ConstruirPaginas()
        ' Tab Datos
        Dim p0 As New RadPageViewPage("Datos del Producto")
        Dim g As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20), .AutoScroll = True}
        txtCodigo = Campo(g, "CÓDIGO *", 16, 10, 150)
        txtNombre = Campo(g, "NOMBRE DEL PRODUCTO *", 180, 10, 470)

        g.Controls.Add(Seccion("CLASIFICACIÓN", 64))
        FilaLookup(g, "Familia", 88, txtIdFamilia, btnFamilia, lblFamilia, AddressOf OnBuscarFamilia)
        FilaLookup(g, "Unidad Inv.", 120, txtIdUnidadInv, btnUnidadInv, lblUnidadInv, AddressOf OnBuscarUnidadInv)
        FilaLookup(g, "Unidad Costo", 152, txtIdUnidadCosto, btnUnidadCosto, lblUnidadCosto, AddressOf OnBuscarUnidadCosto)
        FilaLookup(g, "IVA Venta", 184, txtIdIvaVenta, btnIvaVenta, lblIvaVenta, AddressOf OnBuscarIvaVenta)
        FilaLookup(g, "IVA Compra", 216, txtIdIvaCompra, btnIvaCompra, lblIvaCompra, AddressOf OnBuscarIvaCompra)
        FilaLookup(g, "IEPS", 248, txtIdIeps, btnIeps, lblIeps, AddressOf OnBuscarIeps)

        g.Controls.Add(Seccion("PRECIOS", 290))
        txtPVenta = Campo(g, "PRECIO VENTA", 16, 314, 120)
        txtDescuento = Campo(g, "DESCUENTO", 150, 314, 100)
        txtPCompra = Campo(g, "PRECIO COMPRA", 264, 314, 120)

        g.Controls.Add(Seccion("INVENTARIO", 366))
        txtPeso = Campo(g, "PESO PROMEDIO", 16, 390, 120)
        txtVarPeso = Campo(g, "VARIACIÓN PESO", 150, 390, 120)
        chkAlmacenable = New RadCheckBox With {.Text = "Almacenable", .Location = New Point(290, 410)}
        chkLotes = New RadCheckBox With {.Text = "Lotes del fabricante", .Location = New Point(410, 410)}
        chkInactivo = New RadCheckBox With {.Text = "Inactivo", .Location = New Point(560, 410)}
        g.Controls.AddRange({chkAlmacenable, chkLotes, chkInactivo})

        g.Controls.Add(Seccion("PEDIMENTO", 448))
        txtPedNumero = Campo(g, "NÚMERO", 16, 472, 150)
        g.Controls.Add(Etiqueta("FECHA", 180, 472))
        dtPedFecha = New RadDateTimePicker With {.Location = New Point(180, 490), .Width = 120, .Format = DateTimePickerFormat.Custom, .CustomFormat = "dd/MM/yyyy"}
        g.Controls.Add(dtPedFecha)
        txtPedAduana = Campo(g, "ADUANA", 316, 472, 150)

        p0.Controls.Add(g)
        pv.Pages.Add(p0)

        ' Tab Imagen
        _imgPag = New RadPageViewPage("Imagen")
        Dim gi As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20)}
        picImagen = New PictureBox With {.Location = New Point(16, 16), .Size = New Size(280, 280), .SizeMode = PictureBoxSizeMode.Zoom,
            .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.FromArgb(250, 251, 252)}
        gi.Controls.Add(picImagen)
        gi.Controls.Add(Etiqueta("CARACTERÍSTICAS", 316, 16))
        txtCaract = New RadTextBox With {.Location = New Point(316, 36), .Size = New Size(360, 120), .Multiline = True, .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(txtCaract)
        gi.Controls.Add(txtCaract)
        btnImgSel = New RadButton With {.Text = "Seleccionar imagen", .Location = New Point(316, 172), .Size = New Size(170, 30)}
        AddHandler btnImgSel.Click, AddressOf OnImgSeleccionar
        btnImgGuardar = New RadButton With {.Text = "Guardar imagen y características", .ForeColor = VerdeC, .Location = New Point(316, 210), .Size = New Size(230, 30)}
        AddHandler btnImgGuardar.Click, AddressOf OnImgGuardar
        btnImgQuitar = New RadButton With {.Text = "Quitar imagen", .ForeColor = RojoC, .Location = New Point(316, 248), .Size = New Size(170, 30)}
        AddHandler btnImgQuitar.Click, AddressOf OnImgQuitar
        gi.Controls.AddRange({btnImgSel, btnImgGuardar, btnImgQuitar})
        _imgPag.Controls.Add(gi)
        pv.Pages.Add(_imgPag)
    End Sub

    ' ── Helpers de layout ────────────────────────────────────────────
    Private Function Etiqueta(t As String, x As Integer, y As Integer) As Label
        Return New Label With {.Text = t, .Location = New Point(x, y), .AutoSize = True, .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)}
    End Function
    Private Function Seccion(t As String, y As Integer) As Label
        Return New Label With {.Text = t, .Location = New Point(16, y), .AutoSize = True, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Navy}
    End Function
    Private Function Campo(host As Panel, texto As String, x As Integer, y As Integer, w As Integer) As RadTextBox
        host.Controls.Add(Etiqueta(texto, x, y))
        Dim t As New RadTextBox With {.Location = New Point(x, y + 18), .Size = New Size(w, 24), .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(t)
        host.Controls.Add(t)
        Return t
    End Function
    Private Sub FilaLookup(host As Panel, etiqueta As String, y As Integer, ByRef txtId As RadTextBox, ByRef btn As RadButton, ByRef lblName As Label, handler As EventHandler)
        host.Controls.Add(New Label With {.Text = etiqueta, .Location = New Point(16, y + 3), .Size = New Size(90, 18), .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        txtId = New RadTextBox With {.Location = New Point(110, y), .Size = New Size(60, 24), .ReadOnly = True, .Font = New Font("Segoe UI", 10.0F)}
        host.Controls.Add(txtId)
        btn = New RadButton With {.Text = "...", .Location = New Point(176, y), .Size = New Size(34, 26)}
        AddHandler btn.Click, handler
        host.Controls.Add(btn)
        lblName = New Label With {.Location = New Point(216, y + 3), .Size = New Size(440, 20), .ForeColor = Navy, .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .Text = "—"}
        host.Controls.Add(lblName)
    End Sub

    ' ── Datos ────────────────────────────────────────────────────────
    Private Sub CargarCatalogos()
        Try
            Cursor = Cursors.WaitCursor
            _ivas = Admin_SafeIva()
            _iepsList = Admin_SafeIeps()
            _unidades = ListarUnidades()
            Estado("Use Buscar para seleccionar un producto, o pulse Nuevo.")
        Catch ex As Exception
            MessageBox.Show("Error al cargar catálogos: " & ex.Message, "Productos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Function Admin_SafeIva() As List(Of TablaIva)
        Try : Return ListarIva() : Catch : Return New List(Of TablaIva) : End Try
    End Function
    Private Function Admin_SafeIeps() As List(Of TablaIeps)
        Try : Return ListarIeps() : Catch : Return New List(Of TablaIeps) : End Try
    End Function

    Private Function NombreUnidad(id As Integer) As String
        Dim u = _unidades.FirstOrDefault(Function(x) x.Id_Unidad = id)
        Return If(u IsNot Nothing, $"{u.N_UnidadAbr} — {u.N_Unidad}", "—")
    End Function
    Private Function NombreIva(id As Integer) As String
        Dim v = _ivas.FirstOrDefault(Function(x) x.Id_Iva = id)
        Return If(v IsNot Nothing, v.N_Iva, "—")
    End Function
    Private Function NombreIeps(id As Integer) As String
        Dim v = _iepsList.FirstOrDefault(Function(x) x.Id_IEPS = id)
        Return If(v IsNot Nothing, v.N_IEPS, "—")
    End Function

    Private Sub CargarProducto(id As Integer)
        Try
            Cursor = Cursors.WaitCursor
            _prod = ObtenerProducto(id)
            If _prod Is Nothing Then Estado("Producto no encontrado.") : Return
            _editando = False : _esNuevo = False
            _app = Nothing : _imgPendiente = Nothing
            SeleccionarRegistro(_prod.Id_Producto)
            VolcarFormulario()
            ActualizarUi()
            Estado($"Producto: {_prod.C_Producto} — {_prod.N_Producto}")
        Catch ex As Exception
            MessageBox.Show("Error al cargar el producto: " & ex.Message, "Productos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub VolcarFormulario()
        txtCodigo.Text = _prod.C_Producto : txtNombre.Text = _prod.N_Producto
        txtIdFamilia.Text = _prod.Id_Familia.ToString() : lblFamilia.Text = If(_prod.N_Familia = "", "—", _prod.N_Familia)
        txtIdUnidadInv.Text = _prod.Id_Unidad_Inv.ToString() : lblUnidadInv.Text = NombreUnidad(_prod.Id_Unidad_Inv)
        txtIdUnidadCosto.Text = _prod.Id_Unidad_Costo.ToString() : lblUnidadCosto.Text = NombreUnidad(_prod.Id_Unidad_Costo)
        txtIdIvaVenta.Text = _prod.Id_IvaVenta.ToString() : lblIvaVenta.Text = If(_prod.N_IvaVenta = "", NombreIva(_prod.Id_IvaVenta), _prod.N_IvaVenta)
        txtIdIvaCompra.Text = _prod.Id_IvaCompra.ToString() : lblIvaCompra.Text = NombreIva(_prod.Id_IvaCompra)
        txtIdIeps.Text = _prod.Id_IEPS.ToString() : lblIeps.Text = If(_prod.Id_IEPS > 0, NombreIeps(_prod.Id_IEPS), "—")
        txtPVenta.Text = _prod.PrecioVenta.ToString("0.####") : txtDescuento.Text = _prod.Descuento.ToString("0.####") : txtPCompra.Text = _prod.PrecioCompra.ToString("0.####")
        txtPeso.Text = _prod.PesoProm.ToString("0.####") : txtVarPeso.Text = _prod.VarPeso.ToString("0.####")
        chkAlmacenable.Checked = _prod.Almacenable : chkLotes.Checked = _prod.LotesInv : chkInactivo.Checked = _prod.DesActivo
        txtPedNumero.Text = _prod.Ped_Numero
        dtPedFecha.Value = If(_prod.Ped_Fecha < New Date(1901, 1, 1), Date.Today, _prod.Ped_Fecha)
        txtPedAduana.Text = _prod.Ped_Aduana
    End Sub

    Private Sub LimpiarFormulario()
        For Each t In {txtCodigo, txtNombre, txtPVenta, txtDescuento, txtPCompra, txtPeso, txtVarPeso}
            t.Text = ""
        Next
        For Each pair In {(txtIdFamilia, lblFamilia), (txtIdUnidadInv, lblUnidadInv), (txtIdUnidadCosto, lblUnidadCosto),
                          (txtIdIvaVenta, lblIvaVenta), (txtIdIvaCompra, lblIvaCompra), (txtIdIeps, lblIeps)}
            pair.Item1.Text = "0" : pair.Item2.Text = "—"
        Next
        chkAlmacenable.Checked = True : chkLotes.Checked = True : chkInactivo.Checked = False
        txtPedNumero.Text = "S/N" : dtPedFecha.Value = Date.Today : txtPedAduana.Text = "S/A"
    End Sub

    Private Function VolcarA() As Producto
        Dim p As New Producto With {
            .C_Producto = txtCodigo.Text.Trim(), .N_Producto = txtNombre.Text.Trim(),
            .Id_Familia = ParseInt(txtIdFamilia.Text), .Id_Unidad_Inv = ParseInt(txtIdUnidadInv.Text), .Id_Unidad_Costo = ParseInt(txtIdUnidadCosto.Text),
            .Id_IvaVenta = ParseInt(txtIdIvaVenta.Text), .Id_IvaCompra = ParseInt(txtIdIvaCompra.Text), .Id_IEPS = ParseInt(txtIdIeps.Text),
            .PrecioVenta = ParseDec(txtPVenta.Text), .Descuento = ParseDec(txtDescuento.Text), .PrecioCompra = ParseDec(txtPCompra.Text),
            .PesoProm = ParseDec(txtPeso.Text), .VarPeso = ParseDec(txtVarPeso.Text),
            .Almacenable = chkAlmacenable.Checked, .LotesInv = chkLotes.Checked, .DesActivo = chkInactivo.Checked,
            .Ped_Numero = If(txtPedNumero.Text.Trim() = "", "S/N", txtPedNumero.Text.Trim()), .Ped_Fecha = dtPedFecha.Value.Date,
            .Ped_Aduana = If(txtPedAduana.Text.Trim() = "", "S/A", txtPedAduana.Text.Trim())}
        If _prod IsNot Nothing Then p.Id_Producto = _prod.Id_Producto
        Return p
    End Function

    Private Function ParseInt(s As String) As Integer
        Dim v As Integer : Integer.TryParse(s, v) : Return v
    End Function
    Private Function ParseDec(s As String) As Decimal
        Dim v As Decimal : Decimal.TryParse(s, v) : Return v
    End Function

    ' ── Acciones ─────────────────────────────────────────────────────
    Private Sub OnBuscar(sender As Object, e As EventArgs)
        ' Búsqueda server-side limitada a la familia del prefiltro (0 = todas), con límite.
        Using dlg As New frmLookupProductos(_filtroFamiliaId, lblFiltroFam.Text, If(_prod IsNot Nothing, _prod.Id_Producto, 0))
            If dlg.ShowDialog(Me) = DialogResult.OK AndAlso dlg.Seleccion IsNot Nothing Then
                CargarProducto(dlg.Seleccion.Id_Producto)
            End If
        End Using
    End Sub

    Private Sub OnFiltroFamilia(sender As Object, e As EventArgs)
        Using dlg As New frmLookup("Seleccionar familia (filtro)", ListarFamilias(),
            {("Id_Familia", "#", 60), ("N_Familia", "Familia", 0)}, "Id_Familia", _filtroFamiliaId)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim f = TryCast(dlg.Seleccion, Familia)
                If f IsNot Nothing Then
                    _filtroFamiliaId = f.Id_Familia : txtFiltroFam.Text = f.Id_Familia.ToString() : lblFiltroFam.Text = f.N_Familia
                End If
            End If
        End Using
    End Sub

    Private Sub OnFiltroQuitar(sender As Object, e As EventArgs)
        _filtroFamiliaId = 0 : txtFiltroFam.Text = "0" : lblFiltroFam.Text = "(Todas)"
    End Sub

    Private Sub OnNuevo(sender As Object, e As EventArgs)
        If Not _perm.Insert Then MsgPermiso("INSERT") : Return
        _prod = Nothing : _app = Nothing : _imgPendiente = Nothing
        _editando = True : _esNuevo = True
        LimpiarFormulario()
        ActualizarUi()
        pv.SelectedPage = pv.Pages(0)
        txtCodigo.Focus()
    End Sub

    Private Sub OnEditar(sender As Object, e As EventArgs)
        If _prod Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso("WRITE") : Return
        If _bloqueo.Bloqueado Then Return
        _editando = True : _esNuevo = False
        ActualizarUi()
    End Sub

    Private Sub OnCancelar(sender As Object, e As EventArgs)
        _editando = False : _esNuevo = False
        If _prod IsNot Nothing Then CargarProducto(_prod.Id_Producto) Else ActualizarUi()
    End Sub

    Private Sub OnGuardar(sender As Object, e As EventArgs)
        If txtCodigo.Text.Trim() = "" OrElse txtNombre.Text.Trim() = "" Then
            MessageBox.Show("Código y nombre son requeridos.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Dim p = VolcarA()
        If p.Id_Familia <= 0 OrElse p.Id_Unidad_Inv <= 0 OrElse p.Id_IvaVenta <= 0 Then
            MessageBox.Show("Familia, Unidad de Inventario e IVA de Venta son requeridos.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Try
            Cursor = Cursors.WaitCursor
            Dim id As Integer
            If _esNuevo Then
                id = CrearProducto(p) : Estado("Producto creado.")
            Else
                ActualizarProducto(p) : id = p.Id_Producto : Estado("Producto actualizado.")
            End If
            CargarProducto(id)
        Catch ex As Exception
            MessageBox.Show("Error al guardar: " & ex.Message, "Productos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnEliminar(sender As Object, e As EventArgs)
        If _prod Is Nothing Then Return
        If Not _perm.Delete Then MsgPermiso("DELETE") : Return
        If _bloqueo.Bloqueado Then Return
        If MessageBox.Show($"¿Eliminar ""{_prod.N_Producto}""?", "Productos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Cursor = Cursors.WaitCursor
            If EliminarProducto(_prod.Id_Producto) Then
                _prod = Nothing : ActualizarUi() : Estado("Producto eliminado.")
            Else
                MessageBox.Show("El producto tiene movimientos y no puede eliminarse.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Catch ex As Exception
            MessageBox.Show("Error al eliminar: " & ex.Message, "Productos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Lookups ──────────────────────────────────────────────────────
    Private Sub OnBuscarFamilia(sender As Object, e As EventArgs)
        Using dlg As New frmLookup("Seleccionar familia", ListarFamilias(), {("Id_Familia", "#", 60), ("N_Familia", "Familia", 0)}, "Id_Familia", ParseInt(txtIdFamilia.Text))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim f = TryCast(dlg.Seleccion, Familia)
                If f IsNot Nothing Then txtIdFamilia.Text = f.Id_Familia.ToString() : lblFamilia.Text = f.N_Familia
            End If
        End Using
    End Sub
    Private Sub OnBuscarUnidadInv(sender As Object, e As EventArgs)
        SeleccionarUnidad(txtIdUnidadInv, lblUnidadInv)
    End Sub
    Private Sub OnBuscarUnidadCosto(sender As Object, e As EventArgs)
        SeleccionarUnidad(txtIdUnidadCosto, lblUnidadCosto)
    End Sub
    Private Sub SeleccionarUnidad(txtId As RadTextBox, lblName As Label)
        Using dlg As New frmLookup("Seleccionar unidad", _unidades, {("Id_Unidad", "#", 60), ("N_UnidadAbr", "Abrev.", 90), ("N_Unidad", "Nombre", 0)}, "Id_Unidad", ParseInt(txtId.Text))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim u = TryCast(dlg.Seleccion, Unidad)
                If u IsNot Nothing Then txtId.Text = u.Id_Unidad.ToString() : lblName.Text = $"{u.N_UnidadAbr} — {u.N_Unidad}"
            End If
        End Using
    End Sub
    Private Sub OnBuscarIvaVenta(sender As Object, e As EventArgs)
        SeleccionarIva(txtIdIvaVenta, lblIvaVenta)
    End Sub
    Private Sub OnBuscarIvaCompra(sender As Object, e As EventArgs)
        SeleccionarIva(txtIdIvaCompra, lblIvaCompra)
    End Sub
    Private Sub SeleccionarIva(txtId As RadTextBox, lblName As Label)
        Using dlg As New frmLookup("Seleccionar IVA", _ivas, {("Id_Iva", "#", 60), ("N_Iva", "IVA", 0)}, "Id_Iva", ParseInt(txtId.Text))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim v = TryCast(dlg.Seleccion, TablaIva)
                If v IsNot Nothing Then txtId.Text = v.Id_Iva.ToString() : lblName.Text = v.N_Iva
            End If
        End Using
    End Sub
    Private Sub OnBuscarIeps(sender As Object, e As EventArgs)
        Using dlg As New frmLookup("Seleccionar IEPS", _iepsList, {("Id_IEPS", "#", 60), ("N_IEPS", "IEPS", 0)}, "Id_IEPS", ParseInt(txtIdIeps.Text))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim v = TryCast(dlg.Seleccion, TablaIeps)
                If v IsNot Nothing Then txtIdIeps.Text = v.Id_IEPS.ToString() : lblIeps.Text = v.N_IEPS
            End If
        End Using
    End Sub

    ' ── Imagen ───────────────────────────────────────────────────────
    Private Sub Pv_SelectedPageChanged(sender As Object, e As EventArgs)
        If pv.SelectedPage Is _imgPag AndAlso _prod IsNot Nothing AndAlso Not _esNuevo Then CargarImagen()
    End Sub

    Private Sub CargarImagen()
        Try
            _app = ObtenerProductoApp(_prod.Id_Producto)
            _imgPendiente = Nothing
            txtCaract.Text = If(_app IsNot Nothing, _app.Caracteristicas, "")
            MostrarImagen(If(_app IsNot Nothing, _app.ImagenGR, Nothing))
        Catch
            picImagen.Image = Nothing
        End Try
    End Sub

    Private Sub MostrarImagen(bytes As Byte())
        picImagen.Image = Nothing
        If bytes IsNot Nothing AndAlso bytes.Length > 0 Then
            Try
                Using ms As New MemoryStream(bytes)
                    picImagen.Image = New Bitmap(ms)
                End Using
            Catch
            End Try
        End If
    End Sub

    Private Sub OnImgSeleccionar(sender As Object, e As EventArgs)
        If _prod Is Nothing OrElse Not _perm.Write Then MsgPermiso("WRITE") : Return
        Using ofd As New OpenFileDialog With {.Title = "Seleccionar imagen", .Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif"}
            If ofd.ShowDialog(Me) = DialogResult.OK Then
                Dim bytes = File.ReadAllBytes(ofd.FileName)
                If bytes.Length > 2 * 1024 * 1024 Then
                    MessageBox.Show("La imagen no debe superar 2 MB.", "Imagen", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
                End If
                _imgPendiente = bytes
                MostrarImagen(bytes)
                Estado($"Imagen seleccionada ({bytes.Length \ 1024} KB). Pulse Guardar.")
            End If
        End Using
    End Sub

    Private Sub OnImgGuardar(sender As Object, e As EventArgs)
        If _prod Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso("WRITE") : Return
        Dim app As New ProductoApp With {
            .Id_Producto = _prod.Id_Producto, .N_Producto = _prod.N_Producto, .Caracteristicas = txtCaract.Text.Trim(),
            .Origen = If(_app IsNot Nothing, _app.Origen, ""), .Presentacion = If(_app IsNot Nothing, _app.Presentacion, ""),
            .Tipo = If(_app IsNot Nothing, _app.Tipo, ""), .Marca = If(_app IsNot Nothing, _app.Marca, ""),
            .ImagenCH = If(_imgPendiente IsNot Nothing, _imgPendiente, If(_app IsNot Nothing, _app.ImagenCH, Nothing)),
            .ImagenGR = If(_imgPendiente IsNot Nothing, _imgPendiente, If(_app IsNot Nothing, _app.ImagenGR, Nothing))}
        Try
            Cursor = Cursors.WaitCursor
            GuardarProductoApp(app)
            CargarImagen()
            Estado("Imagen y características guardadas.")
        Catch ex As Exception
            MessageBox.Show("Error al guardar la imagen: " & ex.Message, "Imagen", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnImgQuitar(sender As Object, e As EventArgs)
        If _prod Is Nothing Then Return
        If _imgPendiente IsNot Nothing Then
            _imgPendiente = Nothing : MostrarImagen(If(_app IsNot Nothing, _app.ImagenGR, Nothing)) : Estado("Selección descartada.") : Return
        End If
        If Not _perm.Write Then MsgPermiso("WRITE") : Return
        If MessageBox.Show("¿Quitar la imagen del producto?", "Imagen", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Dim app As New ProductoApp With {.Id_Producto = _prod.Id_Producto, .N_Producto = _prod.N_Producto,
            .Caracteristicas = txtCaract.Text.Trim(), .ImagenCH = Nothing, .ImagenGR = Nothing}
        Try
            Cursor = Cursors.WaitCursor
            GuardarProductoApp(app)
            CargarImagen()
            Estado("Imagen eliminada.")
        Catch ex As Exception
            MessageBox.Show("Error al quitar la imagen: " & ex.Message, "Imagen", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Seguridad ────────────────────────────────────────────────────
    Private Sub CargarPermisos()
        Try
            Dim uid = AppState.Usuario?.IdUsuario
            _perm = If(String.IsNullOrEmpty(uid), New RecursoPermiso(), Seguridad.GetPermisos(uid, RECURSO))
        Catch
            _perm = New RecursoPermiso()
        End Try
    End Sub

    Private Sub SeleccionarRegistro(valor1 As Integer)
        Dim uid = AppState.Usuario?.IdUsuario
        If String.IsNullOrEmpty(uid) OrElse valor1 <= 0 Then _bloqueo = New BloqueoInfo() : Return
        Try
            Dim info = Seguridad.CheckBloqueo(RECURSO, valor1)
            If info.Bloqueado AndAlso Not MismoUsuario(info.Id_Usuario, uid) Then
                _bloqueo = info
            Else
                _bloqueo = New BloqueoInfo()
                Seguridad.AdquirirBloqueo(uid, RECURSO, valor1, _registroAnterior)
                _registroAnterior = valor1
            End If
        Catch
            _bloqueo = New BloqueoInfo()
        End Try
    End Sub

    Private Function MismoUsuario(a As String, b As String) As Boolean
        Return String.Equals(If(a, "").Trim(), If(b, "").Trim(), StringComparison.OrdinalIgnoreCase)
    End Function

    Private Sub MsgPermiso(p As String)
        MessageBox.Show($"Sin permiso {p} (recurso 7).", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    ' ── Estado visual ────────────────────────────────────────────────
    Private Sub ActualizarUi()
        Dim hay = _prod IsNot Nothing
        Dim mostrar = _editando OrElse hay
        pnlEmpty.Visible = Not mostrar
        If mostrar Then pv.BringToFront() Else pnlEmpty.BringToFront()

        Dim bloqueado = _bloqueo.Bloqueado
        btnBuscar.Visible = Not _editando
        btnNuevo.Visible = Not _editando
        btnEditar.Visible = Not _editando
        btnEliminar.Visible = Not _editando
        btnGuardar.Visible = _editando
        btnCancelar.Visible = _editando
        btnNuevo.Enabled = _perm.Insert
        btnEditar.Enabled = hay AndAlso _perm.Write AndAlso Not bloqueado
        btnEliminar.Enabled = hay AndAlso _perm.Delete AndAlso Not bloqueado

        _tip.SetToolTip(btnEditar, If(Not _perm.Write, "Sin permiso WRITE", If(bloqueado, "Registro bloqueado", "Editar")))
        _chips.Actualizar(_perm)

        pnlLock.Visible = bloqueado
        If bloqueado Then lblLock.Text = "🔒  Registro bloqueado — en uso por " & If(String.IsNullOrEmpty(_bloqueo.N_Usuario), _bloqueo.Id_Usuario, _bloqueo.N_Usuario)

        lblBadge.Visible = _editando
        lblBadge.Text = If(_esNuevo, "● NUEVO REGISTRO", "● EDITANDO")

        Dim ro = Not _editando
        For Each t In {txtCodigo, txtNombre, txtPVenta, txtDescuento, txtPCompra, txtPeso, txtVarPeso, txtPedNumero, txtPedAduana}
            t.ReadOnly = ro
        Next
        For Each b In {btnFamilia, btnUnidadInv, btnUnidadCosto, btnIvaVenta, btnIvaCompra, btnIeps}
            b.Enabled = _editando
        Next
        For Each c In {chkAlmacenable, chkLotes, chkInactivo}
            c.Enabled = _editando
        Next
        dtPedFecha.Enabled = _editando
        txtCaract.ReadOnly = Not _perm.Write
        Dim puedeImg = hay AndAlso _perm.Write
        btnImgSel.Enabled = puedeImg : btnImgGuardar.Enabled = puedeImg : btnImgQuitar.Enabled = puedeImg
    End Sub

End Class
