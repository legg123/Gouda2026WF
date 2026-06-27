Imports System.ComponentModel
Imports System.IO
Imports Telerik.WinControls.UI

''' <summary>
''' Módulo Catálogos → Productos (recurso 7). Réplica de ProductosView.vue con sus
''' 4 pestañas: "Datos del Producto" (CRUD + lookups + flags + pedimento),
''' "Imagen" (PRODUCTOS_APP: datos comerciales + ImagenCH/ImagenGR), "Clientes"
''' (precios/descuentos por cliente, PROD_CLIENTE) y "Proveedores" (precios por
''' proveedor, solo lectura). Prefiltro por familia + búsqueda server-side.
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
    Private _modoTodas As Boolean = False   ' True = "Mostrar todas": búsqueda multi-familia

    ' Catálogos cacheados (resolución de nombres)
    Private _ivas As New List(Of TablaIva)
    Private _iepsList As New List(Of TablaIeps)
    Private _unidades As New List(Of Unidad)

    ' Imagen
    Private _app As ProductoApp
    Private _imgPendCH, _imgPendGR As Byte()
    Private _quitarCH, _quitarGR As Boolean

    ' Pestañas
    Private _pgImagen, _pgClientes, _pgProveedores As RadPageViewPage

    ' Clientes (precios por cliente)
    Private _pcFull As New List(Of PrecioClienteProd)
    Private _pcSel As PrecioClienteProd
    Private _pcCargadoPara As Integer = -1

    ' Proveedores (precios por proveedor)
    Private _ppFull As New List(Of PrecioProveedorProd)
    Private _ppCargadoPara As Integer = -1

    ' Controles armazón
    Private pv As RadPageView
    Private pnlEmpty, pnlLock As Panel
    Private lblLock, lblBadge, lblEmpty As Label
    Private _chips As ChipsPermisos
    Private btnBuscar, btnNuevo, btnEditar, btnEliminar, btnGuardar, btnCancelar As RadButton
    Private txtFiltroFam As RadTextBox
    Private btnFiltroFam As RadButton
    Private lblFiltroFam As Label

    ' Datos
    Private txtId, txtClave, txtNombre As RadTextBox
    Private txtIdFamilia, txtIdUnidadInv, txtIdUnidadCosto, txtIdIvaVenta, txtIdIvaCompra, txtIdIeps As RadTextBox
    Private btnFamilia, btnUnidadInv, btnUnidadCosto, btnIvaVenta, btnIvaCompra, btnIeps As RadButton
    Private lblFamilia, lblUnidadInv, lblUnidadCosto, lblIvaVenta, lblIvaCompra, lblIeps As Label
    Private txtPVenta, txtPCompra, txtPeso, txtVarPeso As RadTextBox
    Private chkDescuento, chkInactivo, chkAlmacenable, chkLotes As RadCheckBox
    Private txtPedNumero, txtPedAduana As RadTextBox
    Private dtPedFecha As RadDateTimePicker
    Private lblInfoDatos As Label

    ' Imagen
    Private txtAppNombre, txtMarca, txtOrigen, txtPresentacion, txtTipo As RadTextBox
    Private txtCaract As RadTextBox
    Private picCH, picGR As PictureBox
    Private btnImgGrabar, btnChSel, btnChQuitar, btnGrSel, btnGrQuitar As RadButton

    ' Clientes
    Private gridPC As RadGridView
    Private txtBuscarPC, txtMonto, txtDescPct, txtClienteId As RadTextBox
    Private chkEnPorcentaje, chkProdDesc As RadCheckBox
    Private dtVigencia As RadDateTimePicker
    Private lblClienteSel, lblMarcados, lblPVentaPC, lblBuscarSel, lblCountPC As Label
    Private btnMarcarTodos, btnAumentar, btnDisminuir, btnIgualar, btnGrabarPC As RadButton
    Private btnBuscarCli, btnInsertarCli, btnActualizarDesc, btnBorrarCli As RadButton
    Private _clienteNuevo As ClienteLista

    ' Proveedores
    Private gridPP As RadGridView
    Private txtBuscarPP As RadTextBox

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
        lblEmpty = New Label With {.Dock = DockStyle.Top, .Height = 90, .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 11.0F),
            .TextAlign = ContentAlignment.MiddleCenter, .Text = "Seleccione una familia en el filtro, luego use Buscar o pulse Nuevo."}
        pnlEmpty.Controls.Add(lblEmpty)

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
        lblFiltroFam = New Label With {.Location = New Point(232, 8), .Size = New Size(300, 20), .ForeColor = Navy, .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .Text = "(Ninguna)"}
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
        pv.Pages.Add(ConstruirTabDatos())
        _pgImagen = ConstruirTabImagen() : pv.Pages.Add(_pgImagen)
        _pgClientes = ConstruirTabClientes() : pv.Pages.Add(_pgClientes)
        _pgProveedores = ConstruirTabProveedores() : pv.Pages.Add(_pgProveedores)
    End Sub

    ' ════════════════ TAB DATOS ════════════════
    Private Function ConstruirTabDatos() As RadPageViewPage
        Dim p As New RadPageViewPage("Datos del Producto")
        Dim g As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(16), .AutoScroll = True}

        ' Identificación
        EtiquetaEn(g, "Código (ID)", 16, 8)
        txtId = New RadTextBox With {.Location = New Point(16, 26), .Size = New Size(100, 24), .ReadOnly = True, .Font = New Font("Segoe UI", 10.0F), .Text = "Auto"}
        g.Controls.Add(txtId)
        txtClave = CampoEn(g, "Clave *", 128, 8, 170) : txtClave.MaxLength = 10
        txtNombre = CampoEn(g, "Nombre del Producto *", 310, 8, 430) : txtNombre.MaxLength = 100

        ' Clasificación e Impuestos (2 columnas)
        Dim grpClas As New RadGroupBox With {.Location = New Point(16, 64), .Size = New Size(740, 152), .HeaderText = "Clasificación e Impuestos"}
        FilaLookupEn(grpClas, 12, 30, "Familia *", txtIdFamilia, btnFamilia, lblFamilia, AddressOf OnBuscarFamilia)
        FilaLookupEn(grpClas, 12, 70, "Und. Inv. *", txtIdUnidadInv, btnUnidadInv, lblUnidadInv, AddressOf OnBuscarUnidadInv)
        FilaLookupEn(grpClas, 12, 110, "Und. Compra", txtIdUnidadCosto, btnUnidadCosto, lblUnidadCosto, AddressOf OnBuscarUnidadCosto)
        FilaLookupEn(grpClas, 380, 30, "IEPS", txtIdIeps, btnIeps, lblIeps, AddressOf OnBuscarIeps)
        FilaLookupEn(grpClas, 380, 70, "IVA Compra *", txtIdIvaCompra, btnIvaCompra, lblIvaCompra, AddressOf OnBuscarIvaCompra)
        FilaLookupEn(grpClas, 380, 110, "IVA Venta *", txtIdIvaVenta, btnIvaVenta, lblIvaVenta, AddressOf OnBuscarIvaVenta)
        g.Controls.Add(grpClas)

        ' Precios — checkboxes apilados a la derecha, precios en la fila inferior
        Dim grpPrec As New RadGroupBox With {.Location = New Point(16, 224), .Size = New Size(740, 124), .HeaderText = "Precios"}
        chkDescuento = New RadCheckBox With {.Text = "Descuento", .Location = New Point(560, 26)}
        chkInactivo = New RadCheckBox With {.Text = "Desactivar", .Location = New Point(560, 50)}
        chkAlmacenable = New RadCheckBox With {.Text = "Almacenable", .Location = New Point(560, 74)}
        chkLotes = New RadCheckBox With {.Text = "Lotes del fabricante", .Location = New Point(560, 98)}
        grpPrec.Controls.AddRange({chkDescuento, chkInactivo, chkAlmacenable, chkLotes})
        EtiquetaEn(grpPrec, "Precio Compra", 12, 64)
        grpPrec.Controls.Add(New Label With {.Text = "$", .Location = New Point(12, 84), .Size = New Size(14, 22), .Font = New Font("Segoe UI", 10.0F), .ForeColor = Color.Gray, .TextAlign = ContentAlignment.MiddleCenter})
        txtPCompra = New RadTextBox With {.Location = New Point(26, 84), .Size = New Size(106, 24), .Font = New Font("Segoe UI", 10.0F), .TextAlign = HorizontalAlignment.Right} : Mayus.Registrar(txtPCompra) : grpPrec.Controls.Add(txtPCompra)
        EtiquetaEn(grpPrec, "Precio Venta", 142, 64)
        grpPrec.Controls.Add(New Label With {.Text = "$", .Location = New Point(142, 84), .Size = New Size(14, 22), .Font = New Font("Segoe UI", 10.0F), .ForeColor = Color.Gray, .TextAlign = ContentAlignment.MiddleCenter})
        txtPVenta = New RadTextBox With {.Location = New Point(156, 84), .Size = New Size(106, 24), .Font = New Font("Segoe UI", 10.0F), .TextAlign = HorizontalAlignment.Right} : Mayus.Registrar(txtPVenta) : grpPrec.Controls.Add(txtPVenta)
        txtPeso = CampoEn(grpPrec, "Peso Promedio (kg)", 272, 64, 120) : txtPeso.TextAlign = HorizontalAlignment.Right
        txtVarPeso = CampoEn(grpPrec, "% Var", 402, 64, 90) : txtVarPeso.TextAlign = HorizontalAlignment.Right
        g.Controls.Add(grpPrec)

        ' Pedimento
        Dim grpPed As New RadGroupBox With {.Location = New Point(16, 356), .Size = New Size(740, 90), .HeaderText = "Pedimento"}
        txtPedNumero = CampoEn(grpPed, "Ped. Número", 12, 26, 200)
        EtiquetaEn(grpPed, "Ped. Fecha", 224, 26)
        dtPedFecha = New RadDateTimePicker With {.Location = New Point(224, 44), .Width = 150, .Format = DateTimePickerFormat.Custom, .CustomFormat = "dd/MM/yyyy"}
        grpPed.Controls.Add(dtPedFecha)
        txtPedAduana = CampoEn(grpPed, "Ped. Aduana", 388, 26, 330)
        g.Controls.Add(grpPed)

        ' Info bar
        lblInfoDatos = New Label With {.Location = New Point(16, 450), .Size = New Size(740, 22), .ForeColor = Color.FromArgb(85, 85, 85),
            .Font = New Font("Segoe UI", 8.5F), .TextAlign = ContentAlignment.MiddleLeft, .Visible = False}
        g.Controls.Add(lblInfoDatos)

        p.Controls.Add(g)
        Return p
    End Function

    ' ════════════════ TAB IMAGEN ════════════════
    Private Function ConstruirTabImagen() As RadPageViewPage
        Dim p As New RadPageViewPage("Imagen")
        Dim g As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(16), .AutoScroll = True}

        g.Controls.Add(New Label With {.Text = "Información comercial e imágenes (PRODUCTOS_APP)", .Location = New Point(16, 10), .AutoSize = True,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .ForeColor = Navy})
        btnImgGrabar = New RadButton With {.Text = "Grabar", .ForeColor = VerdeC, .Location = New Point(620, 6), .Size = New Size(130, 30)}
        AddHandler btnImgGrabar.Click, AddressOf OnImgGrabar
        g.Controls.Add(btnImgGrabar)

        txtAppNombre = CampoEn(g, "Nombre (App)", 16, 44, 360)
        txtMarca = CampoEn(g, "Marca", 390, 44, 360)
        txtOrigen = CampoEn(g, "Origen", 16, 94, 230)
        txtPresentacion = CampoEn(g, "Presentación", 260, 94, 230)
        txtTipo = CampoEn(g, "Tipo", 504, 94, 246)

        EtiquetaEn(g, "Características", 16, 144)
        txtCaract = New RadTextBox With {.Location = New Point(16, 162), .Size = New Size(734, 84), .Multiline = True, .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(txtCaract)
        g.Controls.Add(txtCaract)

        ' Imagen Chica
        EtiquetaEn(g, "Imagen Chica (ImagenCH)", 16, 258)
        picCH = New PictureBox With {.Location = New Point(16, 278), .Size = New Size(170, 170), .SizeMode = PictureBoxSizeMode.Zoom,
            .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.FromArgb(250, 251, 252)}
        g.Controls.Add(picCH)
        btnChSel = New RadButton With {.Text = "Imagen", .Location = New Point(196, 278), .Size = New Size(120, 28)}
        AddHandler btnChSel.Click, Sub() SeleccionarImagen(False)
        btnChQuitar = New RadButton With {.Text = "Quitar", .ForeColor = RojoC, .Location = New Point(196, 312), .Size = New Size(120, 28)}
        AddHandler btnChQuitar.Click, Sub() QuitarImagen(False)
        g.Controls.AddRange({btnChSel, btnChQuitar})

        ' Imagen Grande
        EtiquetaEn(g, "Imagen Grande (ImagenGR)", 360, 258)
        picGR = New PictureBox With {.Location = New Point(360, 278), .Size = New Size(220, 220), .SizeMode = PictureBoxSizeMode.Zoom,
            .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.FromArgb(250, 251, 252)}
        g.Controls.Add(picGR)
        btnGrSel = New RadButton With {.Text = "Imagen", .Location = New Point(590, 278), .Size = New Size(120, 28)}
        AddHandler btnGrSel.Click, Sub() SeleccionarImagen(True)
        btnGrQuitar = New RadButton With {.Text = "Quitar", .ForeColor = RojoC, .Location = New Point(590, 312), .Size = New Size(120, 28)}
        AddHandler btnGrQuitar.Click, Sub() QuitarImagen(True)
        g.Controls.AddRange({btnGrSel, btnGrQuitar})

        p.Controls.Add(g)
        Return p
    End Function

    ' ════════════════ TAB CLIENTES ════════════════
    Private Function ConstruirTabClientes() As RadPageViewPage
        Dim p As New RadPageViewPage("Clientes")
        Dim host As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}

        Dim barra As New Panel With {.Dock = DockStyle.Top, .Height = 124, .BackColor = Color.FromArgb(248, 250, 252), .Padding = New Padding(8, 6, 8, 6)}
        AddHandler barra.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, barra.Height - 1, barra.Width, barra.Height - 1)

        ' ── Fieldset Modificación Precio ──
        Dim grpMod As New RadGroupBox With {.Location = New Point(6, 2), .Size = New Size(516, 112), .HeaderText = "Modificación Precio"}
        btnMarcarTodos = New RadButton With {.Text = "Marcar todos", .Location = New Point(12, 26), .Size = New Size(110, 26)}
        AddHandler btnMarcarTodos.Click, AddressOf OnMarcarTodos
        chkEnPorcentaje = New RadCheckBox With {.Text = "En %", .Location = New Point(132, 30)}
        txtMonto = New RadTextBox With {.Location = New Point(196, 28), .Size = New Size(90, 24), .TextAlign = HorizontalAlignment.Right, .Text = "0.00"}
        lblPVentaPC = New Label With {.Location = New Point(12, 60), .Size = New Size(170, 20), .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85), .Text = "P. Venta: $0.00"}
        lblMarcados = New Label With {.Location = New Point(186, 60), .Size = New Size(110, 20), .ForeColor = Navy, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .Text = "0 marcado(s)"}
        btnGrabarPC = New RadButton With {.Text = "Grabar", .ForeColor = VerdeC, .Location = New Point(12, 82), .Size = New Size(110, 26)}
        AddHandler btnGrabarPC.Click, AddressOf OnGrabarPreciosPC
        btnAumentar = New RadButton With {.Text = "Aumentar", .ForeColor = VerdeC, .Location = New Point(388, 24), .Size = New Size(120, 26)}
        AddHandler btnAumentar.Click, Sub() AplicarModPC(1)
        btnDisminuir = New RadButton With {.Text = "Disminuir", .ForeColor = NaranjaC, .Location = New Point(388, 52), .Size = New Size(120, 26)}
        AddHandler btnDisminuir.Click, Sub() AplicarModPC(-1)
        btnIgualar = New RadButton With {.Text = "Igualar P. Venta", .Location = New Point(388, 80), .Size = New Size(120, 26)}
        AddHandler btnIgualar.Click, AddressOf OnIgualarPVenta
        grpMod.Controls.AddRange({btnMarcarTodos, chkEnPorcentaje, txtMonto, lblPVentaPC, lblMarcados, btnGrabarPC, btnAumentar, btnDisminuir, btnIgualar})
        barra.Controls.Add(grpMod)

        ' ── Fieldset Descuento Cliente ──
        Dim grpDesc As New RadGroupBox With {.Location = New Point(530, 2), .Size = New Size(560, 112), .HeaderText = "Descuento Cliente"}
        grpDesc.Controls.Add(New Label With {.Text = "Cliente", .Location = New Point(12, 30), .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        txtClienteId = New RadTextBox With {.Location = New Point(64, 26), .Size = New Size(50, 24), .ReadOnly = True, .Text = "0"}
        lblClienteSel = New Label With {.Location = New Point(122, 30), .Size = New Size(290, 20), .ForeColor = Navy, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .Text = "— seleccione un renglón —"}
        chkProdDesc = New RadCheckBox With {.Text = "Desc.", .Location = New Point(12, 60)}
        grpDesc.Controls.Add(New Label With {.Text = "% Descuento", .Location = New Point(84, 62), .AutoSize = True, .Font = New Font("Segoe UI", 8.5F)})
        txtDescPct = New RadTextBox With {.Location = New Point(168, 58), .Size = New Size(70, 24), .TextAlign = HorizontalAlignment.Right, .Text = "0.00"}
        grpDesc.Controls.Add(New Label With {.Text = "Vigencia", .Location = New Point(246, 62), .AutoSize = True, .Font = New Font("Segoe UI", 8.5F)})
        dtVigencia = New RadDateTimePicker With {.Location = New Point(304, 58), .Width = 120, .Format = DateTimePickerFormat.Custom, .CustomFormat = "dd/MM/yyyy"}
        btnBuscarCli = New RadButton With {.Text = "Buscar cliente", .Location = New Point(12, 82), .Size = New Size(120, 26)}
        AddHandler btnBuscarCli.Click, AddressOf OnBuscarClientePC
        lblBuscarSel = New Label With {.Location = New Point(138, 86), .Size = New Size(280, 18), .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.25F), .Text = "— sin selección —"}
        btnBorrarCli = New RadButton With {.Text = "Borrar", .ForeColor = RojoC, .Location = New Point(434, 24), .Size = New Size(116, 26)}
        AddHandler btnBorrarCli.Click, AddressOf OnBorrarPC
        btnActualizarDesc = New RadButton With {.Text = "Actualizar", .ForeColor = VerdeC, .Location = New Point(434, 52), .Size = New Size(116, 26)}
        AddHandler btnActualizarDesc.Click, AddressOf OnActualizarDescuentoPC
        btnInsertarCli = New RadButton With {.Text = "Insertar", .ForeColor = VerdeC, .Location = New Point(434, 80), .Size = New Size(116, 26)}
        AddHandler btnInsertarCli.Click, AddressOf OnInsertarClientePC
        grpDesc.Controls.AddRange({txtClienteId, lblClienteSel, chkProdDesc, txtDescPct, dtVigencia, btnBuscarCli, lblBuscarSel, btnBorrarCli, btnActualizarDesc, btnInsertarCli})
        barra.Controls.Add(grpDesc)

        Dim busq As New Panel With {.Dock = DockStyle.Top, .Height = 38, .BackColor = Color.White, .Padding = New Padding(10, 6, 10, 6)}
        txtBuscarPC = New RadTextBox With {.Location = New Point(2, 4), .Size = New Size(320, 24), .NullText = "Realizar búsqueda…"}
        AddHandler txtBuscarPC.TextChanged, Sub() RebindPC()
        busq.Controls.Add(txtBuscarPC)
        lblCountPC = New Label With {.Location = New Point(332, 8), .Size = New Size(120, 20), .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.5F), .Text = "0 clientes"}
        busq.Controls.Add(lblCountPC)
        busq.Controls.Add(New Label With {.Text = "clic en una fila para editar el descuento · checkbox para modificar precio", .Location = New Point(470, 8), .AutoSize = True, .ForeColor = Color.Silver, .Font = New Font("Segoe UI", 8.0F)})

        gridPC = New RadGridView With {.Dock = DockStyle.Fill, .ReadOnly = False, .MultiSelect = False, .AutoGenerateColumns = False}
        gridPC.ShowGroupPanel = False
        gridPC.MasterTemplate.AllowAddNewRow = False
        gridPC.MasterTemplate.ShowRowHeaderColumn = False
        gridPC.SelectionMode = GridViewSelectionMode.FullRowSelect
        Dim colChk As New GridViewCheckBoxColumn("Marcado") With {.HeaderText = " ", .FieldName = "Marcado", .Width = 36, .MaxWidth = 36}
        gridPC.Columns.Add(colChk)
        gridPC.Columns.Add(ColTxt("Id_Cliente", "Id", 60, True))
        gridPC.Columns.Add(New GridViewTextBoxColumn("N_Cliente") With {.HeaderText = "Cliente", .FieldName = "N_Cliente", .ReadOnly = True, .Width = 400, .MinWidth = 320})
        gridPC.Columns.Add(ColTxt("Cve_Cliente", "Clave", 80, True))
        Dim colPre As New GridViewDecimalColumn("Precio_Lista") With {.HeaderText = "Precio", .FieldName = "Precio_Lista", .Width = 110, .ReadOnly = True, .FormatString = "{0:N2}", .TextAlignment = ContentAlignment.MiddleRight}
        gridPC.Columns.Add(colPre)
        gridPC.Columns.Add(ColTxt("Und_Venta", "Unidad", 150, True))
        gridPC.Columns.Add(ColTxt("Plazo_Rep", "Plazo", 60, True))
        Dim colAct As New GridViewDateTimeColumn("Fh_Actualizacion") With {.HeaderText = "Actualización", .FieldName = "Fh_Actualizacion", .Width = 130, .ReadOnly = True, .FormatString = "{0:dd/MM/yyyy HH:mm}"}
        gridPC.Columns.Add(colAct)
        Dim colDesc As New GridViewDecimalColumn("Descuento") With {.HeaderText = "% Desc", .FieldName = "Descuento", .Width = 70, .ReadOnly = True, .FormatString = "{0:N2}", .TextAlignment = ContentAlignment.MiddleRight}
        gridPC.Columns.Add(colDesc)
        gridPC.Columns.Add(ColTxt("ProdDesc", "Desc", 50, True))
        Dim colVence As New GridViewDateTimeColumn("Fh_Vencimiento") With {.HeaderText = "Vence", .FieldName = "Fh_Vencimiento", .Width = 100, .ReadOnly = True, .FormatString = "{0:dd/MM/yyyy}"}
        gridPC.Columns.Add(colVence)
        gridPC.AutoSizeColumnsMode = GridViewAutoSizeColumnsMode.Fill
        AddHandler gridPC.CurrentRowChanged, AddressOf OnSelectPC
        AddHandler gridPC.CellValueChanged, Sub() ActualizarMarcados()

        host.Controls.Add(gridPC)
        host.Controls.Add(busq)
        host.Controls.Add(barra)
        p.Controls.Add(host)
        Return p
    End Function

    ' ════════════════ TAB PROVEEDORES ════════════════
    Private Function ConstruirTabProveedores() As RadPageViewPage
        Dim p As New RadPageViewPage("Proveedores")
        Dim host As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}

        Dim busq As New Panel With {.Dock = DockStyle.Top, .Height = 40, .BackColor = Color.FromArgb(248, 250, 252), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler busq.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, busq.Height - 1, busq.Width, busq.Height - 1)
        busq.Controls.Add(New Label With {.Text = "Precios por proveedor (solo lectura) — Buscar:", .Location = New Point(2, 9), .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        txtBuscarPP = New RadTextBox With {.Location = New Point(286, 6), .Size = New Size(320, 24), .NullText = "Filtrar por proveedor, clave, precio..."}
        AddHandler txtBuscarPP.TextChanged, Sub() RebindPP()
        busq.Controls.Add(txtBuscarPP)

        gridPP = New RadGridView With {.Dock = DockStyle.Fill, .ReadOnly = True, .MultiSelect = False, .AutoGenerateColumns = False}
        gridPP.ShowGroupPanel = False
        gridPP.MasterTemplate.AllowAddNewRow = False
        gridPP.MasterTemplate.ShowRowHeaderColumn = False
        gridPP.SelectionMode = GridViewSelectionMode.FullRowSelect
        gridPP.Columns.Add(ColTxt("Id_Proveedor", "Código", 90, True))
        gridPP.Columns.Add(ColTxt("N_Proveedor", "Nombre", 0, True))
        gridPP.Columns.Add(ColTxt("Cve_Proveedor", "Cve. Proveedor", 130, True))
        Dim colPre As New GridViewDecimalColumn("Precio_Lista") With {.HeaderText = "Precio", .FieldName = "Precio_Lista", .Width = 120, .FormatString = "{0:N2}", .TextAlignment = ContentAlignment.MiddleRight}
        gridPP.Columns.Add(colPre)
        gridPP.Columns.Add(ColTxt("Und_Venta", "Und. Venta", 160, True))
        gridPP.Columns.Add(ColTxt("Plazo_Rep", "Plazo Rep.", 90, True))
        Dim colF As New GridViewDateTimeColumn("Fh_Actualizacion") With {.HeaderText = "Fecha Mod.", .FieldName = "Fh_Actualizacion", .Width = 110, .FormatString = "{0:dd/MM/yyyy}"}
        gridPP.Columns.Add(colF)
        gridPP.AutoSizeColumnsMode = GridViewAutoSizeColumnsMode.Fill

        host.Controls.Add(gridPP)
        host.Controls.Add(busq)
        p.Controls.Add(host)
        Return p
    End Function

    ' ── Helpers de layout ────────────────────────────────────────────
    Private Function Etiqueta(t As String, x As Integer, y As Integer) As Label
        Return New Label With {.Text = t, .Location = New Point(x, y), .AutoSize = True, .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)}
    End Function
    Private Sub EtiquetaEn(host As Control, t As String, x As Integer, y As Integer)
        host.Controls.Add(Etiqueta(t, x, y))
    End Sub
    Private Function CampoEn(host As Control, texto As String, x As Integer, y As Integer, w As Integer) As RadTextBox
        host.Controls.Add(Etiqueta(texto, x, y))
        Dim t As New RadTextBox With {.Location = New Point(x, y + 18), .Size = New Size(w, 24), .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(t)
        host.Controls.Add(t)
        Return t
    End Function
    Private Sub FilaLookupEn(host As Control, x As Integer, y As Integer, texto As String, ByRef txtIdRef As RadTextBox, ByRef btn As RadButton, ByRef lblName As Label, handler As EventHandler)
        host.Controls.Add(New Label With {.Text = texto, .Location = New Point(x, y + 3), .Size = New Size(84, 18), .Font = New Font("Segoe UI", 8.25F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        txtIdRef = New RadTextBox With {.Location = New Point(x + 86, y), .Size = New Size(46, 24), .ReadOnly = True, .Font = New Font("Segoe UI", 9.5F)}
        host.Controls.Add(txtIdRef)
        btn = New RadButton With {.Text = "...", .Location = New Point(x + 134, y), .Size = New Size(30, 26)}
        AddHandler btn.Click, handler
        host.Controls.Add(btn)
        lblName = New Label With {.Location = New Point(x + 168, y + 3), .Size = New Size(192, 20), .ForeColor = Navy, .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold), .Text = "—"}
        host.Controls.Add(lblName)
    End Sub
    Private Function ColTxt(field As String, header As String, w As Integer, ro As Boolean) As GridViewTextBoxColumn
        Dim c As New GridViewTextBoxColumn(field) With {.HeaderText = header, .FieldName = field, .ReadOnly = ro}
        If w > 0 Then c.Width = w : c.MinWidth = Math.Min(w, 60)
        Return c
    End Function

    ' ── Catálogos / resolución de nombres ────────────────────────────
    Private Sub CargarCatalogos()
        Try
            Cursor = Cursors.WaitCursor
            _ivas = Admin_SafeIva()
            _iepsList = Admin_SafeIeps()
            _unidades = ListarUnidades()
            Estado("Seleccione una familia en el filtro, luego use Buscar o pulse Nuevo.")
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

    ' ── Carga / volcado ──────────────────────────────────────────────
    Private Sub CargarProducto(id As Integer)
        Try
            Cursor = Cursors.WaitCursor
            _prod = ObtenerProducto(id)
            If _prod Is Nothing Then Estado("Producto no encontrado.") : Return
            _editando = False : _esNuevo = False
            _app = Nothing : _imgPendCH = Nothing : _imgPendGR = Nothing : _quitarCH = False : _quitarGR = False
            _pcCargadoPara = -1 : _ppCargadoPara = -1
            SeleccionarRegistro(_prod.Id_Producto)
            VolcarFormulario()
            ActualizarUi()
            RecargarTabActiva()
            Estado($"Producto: {_prod.C_Producto} — {_prod.N_Producto}")
        Catch ex As Exception
            MessageBox.Show("Error al cargar el producto: " & ex.Message, "Productos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub VolcarFormulario()
        txtId.Text = _prod.Id_Producto.ToString()
        txtClave.Text = _prod.C_Producto : txtNombre.Text = _prod.N_Producto
        txtIdFamilia.Text = _prod.Id_Familia.ToString() : lblFamilia.Text = If(_prod.N_Familia = "", "—", _prod.N_Familia)
        txtIdUnidadInv.Text = _prod.Id_Unidad_Inv.ToString() : lblUnidadInv.Text = NombreUnidad(_prod.Id_Unidad_Inv)
        txtIdUnidadCosto.Text = _prod.Id_Unidad_Costo.ToString() : lblUnidadCosto.Text = If(_prod.Id_Unidad_Costo > 0, NombreUnidad(_prod.Id_Unidad_Costo), "— (misma que inv.)")
        txtIdIvaVenta.Text = _prod.Id_IvaVenta.ToString() : lblIvaVenta.Text = If(_prod.N_IvaVenta = "", NombreIva(_prod.Id_IvaVenta), _prod.N_IvaVenta)
        txtIdIvaCompra.Text = _prod.Id_IvaCompra.ToString() : lblIvaCompra.Text = NombreIva(_prod.Id_IvaCompra)
        txtIdIeps.Text = _prod.Id_IEPS.ToString() : lblIeps.Text = If(_prod.Id_IEPS > 0, NombreIeps(_prod.Id_IEPS), "—")
        txtPVenta.Text = _prod.PrecioVenta.ToString("0.####") : txtPCompra.Text = _prod.PrecioCompra.ToString("0.####")
        txtPeso.Text = _prod.PesoProm.ToString("0.####") : txtVarPeso.Text = _prod.VarPeso.ToString("0.####")
        chkDescuento.Checked = _prod.Descuento <> 0
        chkInactivo.Checked = _prod.DesActivo : chkAlmacenable.Checked = _prod.Almacenable : chkLotes.Checked = _prod.LotesInv
        txtPedNumero.Text = _prod.Ped_Numero
        dtPedFecha.Value = If(_prod.Ped_Fecha < New Date(1901, 1, 1), Date.Today, _prod.Ped_Fecha)
        txtPedAduana.Text = _prod.Ped_Aduana
        ActualizarInfoBar()
    End Sub

    Private Sub ActualizarInfoBar()
        If _prod Is Nothing OrElse _editando Then lblInfoDatos.Visible = False : Return
        Dim estado = If(_prod.DesActivo, "Inactivo", "Activo")
        lblInfoDatos.Text = $"ID: {_prod.Id_Producto}    |    Clave: {_prod.C_Producto}    |    Familia: {If(_prod.N_Familia = "", lblFamilia.Text, _prod.N_Familia)}    |    P. Venta: ${_prod.PrecioVenta:N2}    |    {estado}"
        lblInfoDatos.ForeColor = If(_prod.DesActivo, RojoC, Color.FromArgb(46, 125, 50))
        lblInfoDatos.Visible = True
    End Sub

    Private Sub LimpiarFormulario()
        txtId.Text = "Auto"
        For Each t In {txtClave, txtNombre, txtPVenta, txtPCompra, txtPeso, txtVarPeso}
            t.Text = ""
        Next
        For Each pair In {(txtIdFamilia, lblFamilia), (txtIdUnidadInv, lblUnidadInv), (txtIdUnidadCosto, lblUnidadCosto),
                          (txtIdIvaVenta, lblIvaVenta), (txtIdIvaCompra, lblIvaCompra), (txtIdIeps, lblIeps)}
            pair.Item1.Text = "0" : pair.Item2.Text = "—"
        Next
        ' Si hay familia prefiltrada, precargarla
        If _filtroFamiliaId > 0 Then txtIdFamilia.Text = _filtroFamiliaId.ToString() : lblFamilia.Text = lblFiltroFam.Text
        chkDescuento.Checked = False : chkInactivo.Checked = False
        chkAlmacenable.Checked = True : chkLotes.Checked = True
        txtPedNumero.Text = "S/N" : dtPedFecha.Value = Date.Today : txtPedAduana.Text = "S/A"
        lblInfoDatos.Visible = False
    End Sub

    Private Function VolcarA() As Producto
        Dim p As New Producto With {
            .C_Producto = txtClave.Text.Trim(), .N_Producto = txtNombre.Text.Trim(),
            .Id_Familia = ParseInt(txtIdFamilia.Text), .Id_Unidad_Inv = ParseInt(txtIdUnidadInv.Text), .Id_Unidad_Costo = ParseInt(txtIdUnidadCosto.Text),
            .Id_IvaVenta = ParseInt(txtIdIvaVenta.Text), .Id_IvaCompra = ParseInt(txtIdIvaCompra.Text), .Id_IEPS = ParseInt(txtIdIeps.Text),
            .PrecioVenta = ParseDec(txtPVenta.Text), .Descuento = If(chkDescuento.Checked, 1D, 0D), .PrecioCompra = ParseDec(txtPCompra.Text),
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

    ' ── Acciones CRUD ────────────────────────────────────────────────
    Private Sub OnBuscar(sender As Object, e As EventArgs)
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
                    _filtroFamiliaId = f.Id_Familia : _modoTodas = False
                    txtFiltroFam.Text = f.Id_Familia.ToString() : lblFiltroFam.Text = f.N_Familia
                    ActualizarUi()
                End If
            End If
        End Using
    End Sub

    Private Sub OnFiltroQuitar(sender As Object, e As EventArgs)
        _filtroFamiliaId = 0 : _modoTodas = True : txtFiltroFam.Text = "0" : lblFiltroFam.Text = "(Todas)"
        ActualizarUi()
    End Sub

    Private Sub OnNuevo(sender As Object, e As EventArgs)
        If Not _perm.Insert Then MsgPermiso("INSERT") : Return
        _prod = Nothing : _app = Nothing : _imgPendCH = Nothing : _imgPendGR = Nothing
        _editando = True : _esNuevo = True
        LimpiarFormulario()
        ActualizarUi()
        pv.SelectedPage = pv.Pages(0)
        txtClave.Focus()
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
        If txtClave.Text.Trim() = "" OrElse txtNombre.Text.Trim() = "" Then
            MessageBox.Show("Clave y nombre son requeridos.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Dim p = VolcarA()
        If p.Id_Familia <= 0 OrElse p.Id_Unidad_Inv <= 0 OrElse p.Id_IvaVenta <= 0 OrElse p.Id_IvaCompra <= 0 Then
            MessageBox.Show("Familia, Unidad de Inventario, IVA de Compra e IVA de Venta son requeridos.", "Productos", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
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

    ' ── Lookups Datos ────────────────────────────────────────────────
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
    Private Sub SeleccionarUnidad(txtRef As RadTextBox, lblName As Label)
        Using dlg As New frmLookup("Seleccionar unidad", _unidades, {("Id_Unidad", "#", 60), ("N_UnidadAbr", "Abrev.", 90), ("N_Unidad", "Nombre", 0)}, "Id_Unidad", ParseInt(txtRef.Text))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim u = TryCast(dlg.Seleccion, Unidad)
                If u IsNot Nothing Then txtRef.Text = u.Id_Unidad.ToString() : lblName.Text = $"{u.N_UnidadAbr} — {u.N_Unidad}"
            End If
        End Using
    End Sub
    Private Sub OnBuscarIvaVenta(sender As Object, e As EventArgs)
        SeleccionarIva(txtIdIvaVenta, lblIvaVenta)
    End Sub
    Private Sub OnBuscarIvaCompra(sender As Object, e As EventArgs)
        SeleccionarIva(txtIdIvaCompra, lblIvaCompra)
    End Sub
    Private Sub SeleccionarIva(txtRef As RadTextBox, lblName As Label)
        Using dlg As New frmLookup("Seleccionar IVA", _ivas, {("Id_Iva", "#", 60), ("N_Iva", "IVA", 0)}, "Id_Iva", ParseInt(txtRef.Text))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim v = TryCast(dlg.Seleccion, TablaIva)
                If v IsNot Nothing Then txtRef.Text = v.Id_Iva.ToString() : lblName.Text = v.N_Iva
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

    ' ── Cambio de pestaña ────────────────────────────────────────────
    Private Sub Pv_SelectedPageChanged(sender As Object, e As EventArgs)
        RecargarTabActiva()
    End Sub

    Private Sub RecargarTabActiva()
        If _prod Is Nothing OrElse _esNuevo Then Return
        If pv.SelectedPage Is _pgImagen Then
            CargarImagen()
        ElseIf pv.SelectedPage Is _pgClientes AndAlso _pcCargadoPara <> _prod.Id_Producto Then
            CargarPreciosCliente()
        ElseIf pv.SelectedPage Is _pgProveedores AndAlso _ppCargadoPara <> _prod.Id_Producto Then
            CargarPreciosProveedor()
        End If
    End Sub

    ' ── Imagen ───────────────────────────────────────────────────────
    Private Sub CargarImagen()
        Try
            _app = ObtenerProductoApp(_prod.Id_Producto)
            _imgPendCH = Nothing : _imgPendGR = Nothing : _quitarCH = False : _quitarGR = False
            txtAppNombre.Text = If(_app IsNot Nothing AndAlso _app.N_Producto <> "", _app.N_Producto, _prod.N_Producto)
            txtMarca.Text = If(_app IsNot Nothing, _app.Marca, "")
            txtOrigen.Text = If(_app IsNot Nothing, _app.Origen, "")
            txtPresentacion.Text = If(_app IsNot Nothing, _app.Presentacion, "")
            txtTipo.Text = If(_app IsNot Nothing, _app.Tipo, "")
            txtCaract.Text = If(_app IsNot Nothing, _app.Caracteristicas, "")
            MostrarImagen(picCH, If(_app IsNot Nothing, _app.ImagenCH, Nothing))
            MostrarImagen(picGR, If(_app IsNot Nothing, _app.ImagenGR, Nothing))
        Catch
            picCH.Image = Nothing : picGR.Image = Nothing
        End Try
    End Sub

    Private Sub MostrarImagen(pic As PictureBox, bytes As Byte())
        pic.Image = Nothing
        If bytes IsNot Nothing AndAlso bytes.Length > 0 Then
            Try
                Using ms As New MemoryStream(bytes)
                    pic.Image = New Bitmap(ms)
                End Using
            Catch
            End Try
        End If
    End Sub

    Private Sub SeleccionarImagen(grande As Boolean)
        If _prod Is Nothing OrElse Not _perm.Write Then MsgPermiso("WRITE") : Return
        Using ofd As New OpenFileDialog With {.Title = "Seleccionar imagen", .Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif"}
            If ofd.ShowDialog(Me) = DialogResult.OK Then
                Dim bytes = File.ReadAllBytes(ofd.FileName)
                If bytes.Length > 2 * 1024 * 1024 Then
                    MessageBox.Show("La imagen no debe superar 2 MB.", "Imagen", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
                End If
                If grande Then
                    _imgPendGR = bytes : _quitarGR = False : MostrarImagen(picGR, bytes)
                Else
                    _imgPendCH = bytes : _quitarCH = False : MostrarImagen(picCH, bytes)
                End If
                Estado($"Imagen seleccionada ({bytes.Length \ 1024} KB). Pulse Grabar.")
            End If
        End Using
    End Sub

    Private Sub QuitarImagen(grande As Boolean)
        If _prod Is Nothing Then Return
        If grande Then
            _imgPendGR = Nothing : _quitarGR = True : picGR.Image = Nothing
        Else
            _imgPendCH = Nothing : _quitarCH = True : picCH.Image = Nothing
        End If
        Estado("Imagen marcada para quitar. Pulse Grabar para confirmar.")
    End Sub

    Private Sub OnImgGrabar(sender As Object, e As EventArgs)
        If _prod Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso("WRITE") : Return
        Dim ch As Byte() = If(_imgPendCH IsNot Nothing, _imgPendCH, If(_quitarCH, Nothing, If(_app IsNot Nothing, _app.ImagenCH, Nothing)))
        Dim gr As Byte() = If(_imgPendGR IsNot Nothing, _imgPendGR, If(_quitarGR, Nothing, If(_app IsNot Nothing, _app.ImagenGR, Nothing)))
        Dim app As New ProductoApp With {
            .Id_Producto = _prod.Id_Producto, .N_Producto = txtAppNombre.Text.Trim(),
            .Marca = txtMarca.Text.Trim(), .Origen = txtOrigen.Text.Trim(), .Presentacion = txtPresentacion.Text.Trim(),
            .Tipo = txtTipo.Text.Trim(), .Caracteristicas = txtCaract.Text.Trim(), .ImagenCH = ch, .ImagenGR = gr}
        Try
            Cursor = Cursors.WaitCursor
            GuardarProductoApp(app)
            CargarImagen()
            Estado("Información e imágenes guardadas.")
        Catch ex As Exception
            MessageBox.Show("Error al guardar: " & ex.Message, "Imagen", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Clientes (precios por cliente) ───────────────────────────────
    Private Function PuedeGestionarPC() As Boolean
        Return _prod IsNot Nothing AndAlso Not _esNuevo AndAlso _perm.Write AndAlso Not _bloqueo.Bloqueado
    End Function

    ''' <summary>Recarga precios por cliente. Si <paramref name="idReseleccionar"/> &gt; 0,
    ''' vuelve a seleccionar esa fila tras recargar (no se pierde la selección al Grabar/Actualizar).</summary>
    Private Sub CargarPreciosCliente(Optional idReseleccionar As Integer = 0)
        Try
            Cursor = Cursors.WaitCursor
            _pcFull = ListarPreciosCliente(_prod.Id_Producto)
            _pcCargadoPara = _prod.Id_Producto
            _pcSel = Nothing : _clienteNuevo = Nothing
            txtBuscarPC.Text = ""
            lblPVentaPC.Text = $"P. Venta: ${_prod.PrecioVenta:N2}"
            lblClienteSel.Text = "— seleccione un renglón —"
            lblBuscarSel.Text = "— sin selección —"
            txtClienteId.Text = "0" : chkProdDesc.Checked = False : txtDescPct.Text = "0.00" : dtVigencia.Value = Date.Today
            RebindPC()
            ActualizarMarcados()
            If idReseleccionar > 0 Then SeleccionarFilaPC(idReseleccionar)
        Catch ex As Exception
            Estado("Error al cargar precios por cliente: " & ex.Message)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ''' <summary>Re-selecciona en el grid la fila del cliente indicado (si está visible).</summary>
    Private Sub SeleccionarFilaPC(idCliente As Integer)
        For Each row As GridViewRowInfo In gridPC.Rows
            Dim r = TryCast(row.DataBoundItem, PrecioClienteProd)
            If r IsNot Nothing AndAlso r.Id_Cliente = idCliente Then
                gridPC.CurrentRow = row
                row.IsSelected = True
                Exit For
            End If
        Next
    End Sub

    Private Sub RebindPC(Optional preservarSeleccion As Boolean = False)
        Dim idSel = If(preservarSeleccion AndAlso _pcSel IsNot Nothing, _pcSel.Id_Cliente, 0)
        Dim q = txtBuscarPC.Text.Trim().ToLowerInvariant()
        Dim datos = _pcFull
        If q <> "" Then
            datos = _pcFull.Where(Function(r) PcSearch(r).Contains(q)).ToList()
        End If
        gridPC.DataSource = Nothing
        gridPC.DataSource = New BindingList(Of PrecioClienteProd)(datos)
        If lblCountPC IsNot Nothing Then lblCountPC.Text = $"{_pcFull.Count} cliente(s)"
        If idSel > 0 Then SeleccionarFilaPC(idSel)
    End Sub

    Private Function PcSearch(r As PrecioClienteProd) As String
        Return $"{r.Id_Cliente} {r.N_Cliente} {r.Cve_Cliente} {r.Precio_Lista} {r.Und_Venta} {r.Descuento}".ToLowerInvariant()
    End Function

    Private Sub ActualizarMarcados()
        Dim n = _pcFull.Where(Function(r) r.Marcado).Count()
        lblMarcados.Text = $"{n} marcado(s)"
        btnMarcarTodos.Text = If(n > 0, "Desmarcar todos", "Marcar todos")
        ActualizarBotonesPC()
    End Sub

    ''' <summary>Habilita/inhabilita los botones de la pestaña Clientes según el estado
    ''' (permiso/bloqueo, filas marcadas, fila seleccionada, cliente elegido).</summary>
    Private Sub ActualizarBotonesPC()
        Dim gestiona = PuedeGestionarPC()
        Dim hayMarcados = _pcFull.Any(Function(r) r.Marcado)
        Dim haySel = _pcSel IsNot Nothing
        Dim hayNuevo = _clienteNuevo IsNot Nothing

        btnMarcarTodos.Enabled = gestiona AndAlso _pcFull.Count > 0
        chkEnPorcentaje.Enabled = gestiona
        txtMonto.ReadOnly = Not gestiona
        btnAumentar.Enabled = gestiona AndAlso hayMarcados
        btnDisminuir.Enabled = gestiona AndAlso hayMarcados
        btnIgualar.Enabled = gestiona AndAlso hayMarcados
        btnGrabarPC.Enabled = gestiona AndAlso hayMarcados

        btnBuscarCli.Enabled = gestiona
        btnInsertarCli.Enabled = gestiona AndAlso hayNuevo
        btnBorrarCli.Enabled = gestiona AndAlso haySel
        btnActualizarDesc.Enabled = gestiona AndAlso haySel
        chkProdDesc.Enabled = gestiona AndAlso haySel
        txtDescPct.ReadOnly = Not (gestiona AndAlso haySel)
        dtVigencia.Enabled = gestiona AndAlso haySel
    End Sub

    Private Sub OnMarcarTodos(sender As Object, e As EventArgs)
        Dim marcar = Not _pcFull.Any(Function(r) r.Marcado)
        For Each r In _pcFull : r.Marcado = marcar : Next
        RebindPC(True)
        ActualizarMarcados()
    End Sub

    Private Sub AplicarModPC(signo As Integer)
        If Not PuedeGestionarPC() Then MsgPermiso("WRITE") : Return
        Dim f = ParseDec(txtMonto.Text)
        For Each r In _pcFull
            If Not r.Marcado Then Continue For
            Dim precio = r.Precio_Lista
            If chkEnPorcentaje.Checked Then
                precio = precio * (1 + signo * f / 100D)
            Else
                precio = precio + signo * f
            End If
            r.Precio_Lista = Math.Max(0D, Math.Round(precio, 2))
        Next
        RebindPC(True)
    End Sub

    Private Sub OnIgualarPVenta(sender As Object, e As EventArgs)
        If Not PuedeGestionarPC() Then MsgPermiso("WRITE") : Return
        Dim pv2 = If(_prod IsNot Nothing, _prod.PrecioVenta, 0D)
        For Each r In _pcFull : If r.Marcado Then r.Precio_Lista = pv2
        Next
        RebindPC(True)
    End Sub

    Private Sub OnGrabarPreciosPC(sender As Object, e As EventArgs)
        If Not PuedeGestionarPC() Then MsgPermiso("WRITE") : Return
        Dim marcados = _pcFull.Where(Function(r) r.Marcado).ToList()
        If marcados.Count = 0 Then MessageBox.Show("Marque al menos un registro.", "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        Dim idSel = If(_pcSel IsNot Nothing, _pcSel.Id_Cliente, 0)
        Try
            Cursor = Cursors.WaitCursor
            For Each r In marcados
                ActualizarPrecioCliente(_prod.Id_Producto, r.Id_Cliente, r.Precio_Lista)
            Next
            Estado($"{marcados.Count} precio(s) actualizado(s).")
            CargarPreciosCliente(idSel)
        Catch ex As Exception
            MessageBox.Show("Error al grabar precios: " & ex.Message, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnSelectPC(sender As Object, e As EventArgs)
        Dim r = TryCast(If(gridPC.CurrentRow IsNot Nothing, gridPC.CurrentRow.DataBoundItem, Nothing), PrecioClienteProd)
        _pcSel = r
        If r Is Nothing Then
            txtClienteId.Text = "0" : lblClienteSel.Text = "— seleccione un renglón —"
            ActualizarBotonesPC() : Return
        End If
        txtClienteId.Text = r.Id_Cliente.ToString()
        lblClienteSel.Text = r.N_Cliente
        chkProdDesc.Checked = r.ProdDesc
        txtDescPct.Text = r.Descuento.ToString("0.####")
        dtVigencia.Value = If(r.Fh_Vencimiento < New Date(1901, 1, 1), Date.Today, r.Fh_Vencimiento)
        ActualizarBotonesPC()
    End Sub

    Private Sub OnActualizarDescuentoPC(sender As Object, e As EventArgs)
        If Not PuedeGestionarPC() OrElse _pcSel Is Nothing Then Return
        Dim idSel = _pcSel.Id_Cliente
        Try
            Cursor = Cursors.WaitCursor
            ActualizarDescuentoCliente(_prod.Id_Producto, idSel, chkProdDesc.Checked, ParseDec(txtDescPct.Text), dtVigencia.Value.Date)
            Estado("Descuento actualizado.")
            CargarPreciosCliente(idSel)
        Catch ex As Exception
            MessageBox.Show("Error al actualizar el descuento: " & ex.Message, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnBorrarPC(sender As Object, e As EventArgs)
        If Not PuedeGestionarPC() OrElse _pcSel Is Nothing Then Return
        If MessageBox.Show($"¿Borrar al cliente ""{_pcSel.N_Cliente}"" de la lista de precios de este producto?", "Clientes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Cursor = Cursors.WaitCursor
            BorrarPrecioCliente(_prod.Id_Producto, _pcSel.Id_Cliente)
            Estado("Registro borrado.")
            CargarPreciosCliente()
        Catch ex As Exception
            MessageBox.Show("Error al borrar: " & ex.Message, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ''' <summary>Paso 1: elige un cliente disponible (no asignado aún) y lo deja listo para insertar.</summary>
    Private Sub OnBuscarClientePC(sender As Object, e As EventArgs)
        If Not PuedeGestionarPC() Then MsgPermiso("WRITE") : Return
        Dim disponibles = ClientesDisponibles(_prod.Id_Producto, Nothing, 200)
        If disponibles.Count = 0 Then MessageBox.Show("No hay clientes disponibles para asignar.", "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Information) : Return
        Using dlg As New frmLookup("Clientes sin precio para este producto", disponibles,
            {("Id_Cliente", "#", 70), ("N_Cliente", "Nombre del Cliente", 0), ("RFC", "RFC", 150)}, "Id_Cliente", 0)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim c = TryCast(dlg.Seleccion, ClienteLista)
                If c IsNot Nothing Then
                    _clienteNuevo = c
                    lblBuscarSel.Text = $"{c.Id_Cliente} · {c.N_Cliente}"
                    lblBuscarSel.ForeColor = Navy
                    ActualizarBotonesPC()
                End If
            End If
        End Using
    End Sub

    ''' <summary>Paso 2: inserta en PROD_CLIENTE el cliente elegido con el precio de venta del producto.</summary>
    Private Sub OnInsertarClientePC(sender As Object, e As EventArgs)
        If Not PuedeGestionarPC() OrElse _clienteNuevo Is Nothing Then Return
        Try
            Cursor = Cursors.WaitCursor
            InsertarPrecioCliente(_prod.Id_Producto, _clienteNuevo.Id_Cliente)
            Estado("Cliente insertado con el precio de venta.")
            CargarPreciosCliente()
        Catch ex As Exception
            MessageBox.Show("Error al insertar: " & ex.Message, "Clientes", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Proveedores (precios por proveedor, solo lectura) ────────────
    Private Sub CargarPreciosProveedor()
        Try
            Cursor = Cursors.WaitCursor
            _ppFull = ListarPreciosProveedor(_prod.Id_Producto)
            _ppCargadoPara = _prod.Id_Producto
            txtBuscarPP.Text = ""
            RebindPP()
        Catch ex As Exception
            Estado("Error al cargar precios por proveedor: " & ex.Message)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub RebindPP()
        Dim q = txtBuscarPP.Text.Trim().ToLowerInvariant()
        Dim datos = _ppFull
        If q <> "" Then
            datos = _ppFull.Where(Function(r) $"{r.Id_Proveedor} {r.N_Proveedor} {r.Cve_Proveedor} {r.Precio_Lista} {r.Und_Venta}".ToLowerInvariant().Contains(q)).ToList()
        End If
        gridPP.DataSource = Nothing
        gridPP.DataSource = New BindingList(Of PrecioProveedorProd)(datos)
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
        If mostrar Then
            pv.BringToFront()
        Else
            lblEmpty.Text = If(_filtroFamiliaId > 0 OrElse _modoTodas,
                $"Use Buscar para seleccionar un producto de {lblFiltroFam.Text}, o pulse Nuevo.",
                "Seleccione una familia en el filtro para ver y gestionar sus productos.")
            pnlEmpty.BringToFront()
        End If

        Dim bloqueado = _bloqueo.Bloqueado
        btnBuscar.Visible = Not _editando
        btnNuevo.Visible = Not _editando
        btnEditar.Visible = Not _editando
        btnEliminar.Visible = Not _editando
        btnGuardar.Visible = _editando
        btnCancelar.Visible = _editando
        Dim hayFamilia = _filtroFamiliaId > 0
        btnBuscar.Enabled = hayFamilia OrElse _modoTodas
        btnNuevo.Enabled = _perm.Insert AndAlso hayFamilia
        btnEditar.Enabled = hay AndAlso _perm.Write AndAlso Not bloqueado
        btnEliminar.Enabled = hay AndAlso _perm.Delete AndAlso Not bloqueado
        _tip.SetToolTip(btnBuscar, If(hayFamilia OrElse _modoTodas, "Buscar producto", "Seleccione primero una familia"))
        _tip.SetToolTip(btnNuevo, If(Not _perm.Insert, "Sin permiso INSERT", If(hayFamilia, "Nuevo producto", "Seleccione primero una familia (no disponible en modo Todas)")))

        _tip.SetToolTip(btnEditar, If(Not _perm.Write, "Sin permiso WRITE", If(bloqueado, "Registro bloqueado", "Editar")))
        _chips.Actualizar(_perm)

        pnlLock.Visible = bloqueado
        If bloqueado Then lblLock.Text = "Registro bloqueado — en uso por " & If(String.IsNullOrEmpty(_bloqueo.N_Usuario), _bloqueo.Id_Usuario, _bloqueo.N_Usuario)

        lblBadge.Visible = _editando
        lblBadge.Text = If(_esNuevo, "● NUEVO REGISTRO", "● EDITANDO")

        Dim ro = Not _editando
        For Each t In {txtClave, txtNombre, txtPVenta, txtPCompra, txtPeso, txtVarPeso, txtPedNumero, txtPedAduana}
            t.ReadOnly = ro
        Next
        For Each b In {btnFamilia, btnUnidadInv, btnUnidadCosto, btnIvaVenta, btnIvaCompra, btnIeps}
            b.Enabled = _editando
        Next
        For Each c In {chkDescuento, chkInactivo, chkAlmacenable, chkLotes}
            c.Enabled = _editando
        Next
        dtPedFecha.Enabled = _editando
        ActualizarInfoBar()

        ' Imagen: editable solo con producto guardado, permiso WRITE y sin bloqueo
        Dim puedeImg = hay AndAlso Not _esNuevo AndAlso _perm.Write AndAlso Not bloqueado
        For Each t In {txtAppNombre, txtMarca, txtOrigen, txtPresentacion, txtTipo}
            t.ReadOnly = Not puedeImg
        Next
        txtCaract.ReadOnly = Not puedeImg
        For Each b In {btnImgGrabar, btnChSel, btnChQuitar, btnGrSel, btnGrQuitar}
            b.Enabled = puedeImg
        Next

        ' Clientes: estado fino (marcados / selección / cliente elegido)
        ActualizarBotonesPC()
    End Sub

End Class
