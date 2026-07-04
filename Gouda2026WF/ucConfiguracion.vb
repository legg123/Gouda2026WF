Imports System.IO
Imports Telerik.WinControls.UI

''' <summary>
''' Administración → Configuración de la Empresa (recurso 34). Réplica de
''' ConfiguracionView.vue con 4 pestañas: Datos Generales (con lookups de
''' País/Estado/Ciudad en cascada), Fiscal/CFD, Folios y Series (solo lectura)
''' y Logo (subir/guardar/quitar en la BD).
''' </summary>
Public Class ucConfiguracion
    Inherits ucModulo

    Private Const RECURSO As Integer = 34
    Private _perm As New RecursoPermiso()
    Private _comp As Compania
    Private _editando As Boolean
    Private _logoPendiente As Byte()

    Private pv As RadPageView
    Private pnlEmpty As Panel
    Private _chips As ChipsPermisos
    Private btnBuscar, btnEditar, btnGuardar, btnCancelar As RadButton
    Private lblBadge As Label

    ' Generales
    Private txtId, txtNombre, txtRFC, txtTel, txtFax, txtDir, txtColonia, txtCP As RadTextBox
    Private txtIdPais, txtIdEstado, txtIdCiudad As RadTextBox
    Private btnPais, btnEstado, btnCiudad As RadButton
    Private lblPais, lblEstado, lblCiudad As Label
    ' Fiscal
    Private txtMC, txtMR, txtCer, txtKey, txtPsw As RadTextBox
    ' Folios
    Private foliosTxt As New Dictionary(Of String, RadTextBox)
    ' Logo
    Private picLogo As PictureBox
    Private btnLogoSel, btnLogoGuardar, btnLogoQuitar As RadButton

    Public Sub New()
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(16)
        CargarPermisos()
        ConstruirUi()
        CargarEmpresaInicial()
        ActualizarUi()
    End Sub

    Private Sub CargarPermisos()
        Try
            Dim uid = AppState.Usuario?.IdUsuario
            _perm = If(String.IsNullOrEmpty(uid), New RecursoPermiso(), Seguridad.GetPermisos(uid, RECURSO))
        Catch
            _perm = New RecursoPermiso()
        End Try
    End Sub

    ' ── Armazón ──────────────────────────────────────────────────────
    Private Sub ConstruirUi()
        Dim card As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        AddHandler card.Paint, Sub(s, e) e.Graphics.DrawRectangle(Pens.Gainsboro, 0, 0, card.Width - 1, card.Height - 1)

        _status = New Label With {.Dock = DockStyle.Bottom, .Height = 24, .BackColor = Color.FromArgb(248, 249, 250),
            .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)}

        pv = New RadPageView With {.Dock = DockStyle.Fill}
        ConstruirPaginas()

        pnlEmpty = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        Dim lblE As New Label With {.Dock = DockStyle.Top, .Height = 90, .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 11.0F),
            .TextAlign = ContentAlignment.MiddleCenter, .Text = "Use Buscar para seleccionar la empresa a configurar."}
        pnlEmpty.Controls.Add(lblE)

        Dim toolbar = ConstruirToolbar()

        card.Controls.Add(pv)
        card.Controls.Add(pnlEmpty)
        card.Controls.Add(toolbar)
        card.Controls.Add(_status)
        Controls.Add(card)
    End Sub

    Private Function ConstruirToolbar() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Color.FromArgb(244, 246, 248), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.Transparent}
        btnBuscar = BotonTool("Buscar", Navy, AddressOf OnBuscar)
        btnEditar = BotonTool("Editar", NaranjaC, AddressOf OnEditar)
        btnGuardar = BotonTool("Guardar", VerdeC, AddressOf OnGuardar)
        btnCancelar = BotonTool("Cancelar", RojoC, AddressOf OnCancelar)
        lblBadge = New Label With {.AutoSize = True, .ForeColor = NaranjaC, .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold), .Margin = New Padding(8, 8, 2, 2), .Visible = False}
        flow.Controls.AddRange({btnBuscar, SepTool(), btnEditar, btnGuardar, btnCancelar, SepTool(), BotonTool("Cerrar", RojoC, Sub() SolicitarCierre()), lblBadge})
        _chips = New ChipsPermisos()
        bar.Controls.Add(flow)
        bar.Controls.Add(_chips)
        Return bar
    End Function

    ' ── Páginas ──────────────────────────────────────────────────────
    Private Sub ConstruirPaginas()
        ' Tab 0: Datos Generales
        Dim p0 As New RadPageViewPage("Datos Generales")
        Dim g0 As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20), .AutoScroll = True}
        txtId = Campo(g0, "ID", 16, 12, 90) : txtId.ReadOnly = True
        txtNombre = Campo(g0, "NOMBRE DE LA EMPRESA *", 120, 12, 430)
        txtRFC = Campo(g0, "RFC", 16, 64, 200)
        txtTel = Campo(g0, "TELÉFONO", 232, 64, 150)
        txtFax = Campo(g0, "FAX", 396, 64, 140)
        txtDir = Campo(g0, "DIRECCIÓN", 16, 116, 330)
        txtColonia = Campo(g0, "COLONIA", 360, 116, 200)
        txtCP = Campo(g0, "C.P.", 574, 116, 90)

        g0.Controls.Add(Seccion("UBICACIÓN", 176))
        FilaUbicacion(g0, "País", 202, txtIdPais, btnPais, lblPais, AddressOf OnBuscarPais)
        FilaUbicacion(g0, "Estado", 234, txtIdEstado, btnEstado, lblEstado, AddressOf OnBuscarEstado)
        FilaUbicacion(g0, "Ciudad", 266, txtIdCiudad, btnCiudad, lblCiudad, AddressOf OnBuscarCiudad)
        p0.Controls.Add(g0)
        pv.Pages.Add(p0)

        ' Tab 1: Fiscal / CFD
        Dim p1 As New RadPageViewPage("Fiscal / CFD")
        Dim g1 As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20), .AutoScroll = True}
        txtMC = Campo(g1, "MÁSCARA CONTABILIDAD (MSKCONTB)", 16, 16, 250)
        txtMR = Campo(g1, "MÁSCARA RFC (MSKRFC)", 288, 16, 250)
        txtCer = Campo(g1, "ARCHIVO CERTIFICADO (.cer)", 16, 76, 400)
        txtKey = Campo(g1, "ARCHIVO LLAVE (.key)", 16, 136, 250)
        txtPsw = Campo(g1, "CONTRASEÑA LLAVE", 288, 136, 250)
        p1.Controls.Add(g1)
        pv.Pages.Add(p1)

        ' Tab 2: Folios y Series (solo lectura)
        Dim p2 As New RadPageViewPage("Folios y Series")
        Dim g2 As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20), .AutoScroll = True}
        g2.Controls.Add(New Label With {.Text = "Valores administrados por el sistema (solo lectura).", .Location = New Point(16, 10),
            .AutoSize = True, .ForeColor = Color.FromArgb(138, 109, 59), .Font = New Font("Segoe UI", 8.5F)})
        Dim folios = {"Serie_Factura", "Cons_Factura", "Cons_Nota_Cargo", "Cons_Nota_Credito", "Folio_Compras", "Folio_Envios",
                      "Folio_Ventas", "Folio_Pedido", "Folio_Recepcion", "Serie_CFD", "Cons_CFD", "Cons_Folios"}
        Dim etiquetas = {"Serie Factura", "Cons. Factura", "Cons. Nota Cargo", "Cons. Nota Crédito", "Folio Compras", "Folio Envíos",
                         "Folio Ventas", "Folio Pedido", "Folio Recepción", "Serie CFD", "Cons. CFD", "Cons. Folios"}
        For i = 0 To folios.Length - 1
            Dim col = i Mod 3, fila = i \ 3
            Dim x = 16 + col * 190, y = 44 + fila * 52
            Dim t = Campo(g2, etiquetas(i), x, y, 160)
            t.ReadOnly = True
            foliosTxt(folios(i)) = t
        Next
        p2.Controls.Add(g2)
        pv.Pages.Add(p2)

        ' Tab 3: Logo
        Dim p3 As New RadPageViewPage("Logo")
        Dim g3 As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20)}
        picLogo = New PictureBox With {.Location = New Point(16, 16), .Size = New Size(300, 220),
            .SizeMode = PictureBoxSizeMode.Zoom, .BorderStyle = BorderStyle.FixedSingle, .BackColor = Color.FromArgb(250, 251, 252)}
        g3.Controls.Add(picLogo)
        btnLogoSel = New RadButton With {.Text = "Seleccionar imagen", .Location = New Point(336, 24), .Size = New Size(170, 30)}
        AddHandler btnLogoSel.Click, AddressOf OnLogoSeleccionar
        btnLogoGuardar = New RadButton With {.Text = "Guardar en base de datos", .ForeColor = VerdeC, .Location = New Point(336, 62), .Size = New Size(210, 30)}
        AddHandler btnLogoGuardar.Click, AddressOf OnLogoGuardar
        btnLogoQuitar = New RadButton With {.Text = "Quitar logo", .ForeColor = RojoC, .Location = New Point(336, 100), .Size = New Size(170, 30)}
        AddHandler btnLogoQuitar.Click, AddressOf OnLogoQuitar
        g3.Controls.AddRange({btnLogoSel, btnLogoGuardar, btnLogoQuitar})
        p3.Controls.Add(g3)
        pv.Pages.Add(p3)
    End Sub

    ' ── Helpers de layout ────────────────────────────────────────────
    Private Function Campo(host As Panel, etiqueta As String, x As Integer, y As Integer, w As Integer) As RadTextBox
        host.Controls.Add(New Label With {.Text = etiqueta, .Location = New Point(x, y), .AutoSize = True,
            .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        Dim t As New RadTextBox With {.Location = New Point(x, y + 18), .Size = New Size(w, 24), .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(t)
        host.Controls.Add(t)
        Return t
    End Function

    Private Function Seccion(t As String, y As Integer) As Label
        Return New Label With {.Text = t, .Location = New Point(16, y), .AutoSize = True,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Navy}
    End Function

    Private Sub FilaUbicacion(host As Panel, etiqueta As String, y As Integer, ByRef txtId As RadTextBox,
                              ByRef btn As RadButton, ByRef lblName As Label, handler As EventHandler)
        host.Controls.Add(New Label With {.Text = etiqueta, .Location = New Point(16, y + 3), .Size = New Size(56, 18),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        txtId = New RadTextBox With {.Location = New Point(76, y), .Size = New Size(60, 24), .ReadOnly = True, .Font = New Font("Segoe UI", 10.0F)}
        host.Controls.Add(txtId)
        btn = New RadButton With {.Text = "...", .Location = New Point(142, y), .Size = New Size(34, 26)}
        AddHandler btn.Click, handler
        host.Controls.Add(btn)
        lblName = New Label With {.Location = New Point(184, y + 3), .Size = New Size(360, 20), .ForeColor = Navy,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .Text = "—"}
        host.Controls.Add(lblName)
    End Sub

    ' ── Datos ────────────────────────────────────────────────────────
    Private Sub CargarEmpresaInicial()
        Try
            Cursor = Cursors.WaitCursor
            Dim lista = Admin.ListarCompanias()
            If lista.Count > 0 Then CargarEmpresa(lista(0).Id_Compania) Else Estado("No hay empresas registradas.")
        Catch ex As Exception
            MessageBox.Show("Error al cargar empresas: " & ex.Message, "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub CargarEmpresa(id As Integer)
        Try
            Cursor = Cursors.WaitCursor
            _comp = Admin.ObtenerCompania(id)
            If _comp Is Nothing Then Estado("Empresa no encontrada.") : Return
            _editando = False
            _logoPendiente = Nothing
            VolcarFormulario()
            CargarLogoBd()
            Estado($"Empresa: {_comp.N_Compania}")
        Catch ex As Exception
            MessageBox.Show("Error al cargar la empresa: " & ex.Message, "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub VolcarFormulario()
        txtId.Text = _comp.Id_Compania.ToString() : txtNombre.Text = _comp.N_Compania
        txtRFC.Text = _comp.RFC : txtTel.Text = _comp.Telefono : txtFax.Text = _comp.FAX
        txtDir.Text = _comp.Direccion : txtColonia.Text = _comp.Colonia : txtCP.Text = _comp.CP
        txtIdPais.Text = _comp.Id_Pais.ToString() : lblPais.Text = If(_comp.N_Pais = "", "—", _comp.N_Pais)
        txtIdEstado.Text = _comp.Id_Estado.ToString() : lblEstado.Text = If(_comp.N_Estado = "", "—", _comp.N_Estado)
        txtIdCiudad.Text = _comp.Id_Ciudad.ToString() : lblCiudad.Text = If(_comp.N_Ciudad = "", "—", _comp.N_Ciudad)
        txtMC.Text = _comp.MSKCONTB : txtMR.Text = _comp.MSKRFC
        txtCer.Text = _comp.Arch_Cer : txtKey.Text = _comp.Arch_Key : txtPsw.Text = _comp.Arch_Psw
        foliosTxt("Serie_Factura").Text = _comp.Serie_Factura : foliosTxt("Cons_Factura").Text = _comp.Cons_Factura.ToString()
        foliosTxt("Cons_Nota_Cargo").Text = _comp.Cons_Nota_Cargo.ToString() : foliosTxt("Cons_Nota_Credito").Text = _comp.Cons_Nota_Credito.ToString()
        foliosTxt("Folio_Compras").Text = _comp.Folio_Compras.ToString() : foliosTxt("Folio_Envios").Text = _comp.Folio_Envios.ToString()
        foliosTxt("Folio_Ventas").Text = _comp.Folio_Ventas.ToString() : foliosTxt("Folio_Pedido").Text = _comp.Folio_Pedido.ToString()
        foliosTxt("Folio_Recepcion").Text = _comp.Folio_Recepcion.ToString() : foliosTxt("Serie_CFD").Text = _comp.Serie_CFD
        foliosTxt("Cons_CFD").Text = _comp.Cons_CFD.ToString() : foliosTxt("Cons_Folios").Text = _comp.Cons_Folios.ToString()
        ActualizarUi()
    End Sub

    Private Sub CargarLogoBd()
        Try
            Dim bytes = Admin.ObtenerLogo(_comp.Id_Compania)
            MostrarLogo(bytes)
        Catch
            picLogo.Image = Nothing
        End Try
    End Sub

    Private Sub MostrarLogo(bytes As Byte())
        picLogo.Image = Nothing
        If bytes IsNot Nothing AndAlso bytes.Length > 0 Then
            Try
                Using ms As New MemoryStream(bytes)
                    picLogo.Image = New Bitmap(ms)
                End Using
            Catch
            End Try
        End If
    End Sub

    ' ── Acciones ─────────────────────────────────────────────────────
    Private Sub OnBuscar(sender As Object, e As EventArgs)
        Dim lista = Admin.ListarCompanias()
        Using dlg As New frmLookup("Seleccionar empresa", lista,
            {("Id_Compania", "#", 60), ("N_Compania", "Empresa", 0), ("RFC", "RFC", 160)},
            "Id_Compania", If(_comp IsNot Nothing, _comp.Id_Compania, 0))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim c = TryCast(dlg.Seleccion, Compania)
                If c IsNot Nothing Then CargarEmpresa(c.Id_Compania)
            End If
        End Using
    End Sub

    Private Sub OnEditar(sender As Object, e As EventArgs)
        If _comp Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso() : Return
        _editando = True : ActualizarUi()
    End Sub

    Private Sub OnCancelar(sender As Object, e As EventArgs)
        If _comp IsNot Nothing Then CargarEmpresa(_comp.Id_Compania)
        _editando = False : ActualizarUi()
    End Sub

    Private Sub OnGuardar(sender As Object, e As EventArgs)
        If _comp Is Nothing Then Return
        If txtNombre.Text.Trim() = "" Then
            MessageBox.Show("El nombre de la empresa es requerido.", "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        _comp.N_Compania = txtNombre.Text.Trim() : _comp.RFC = txtRFC.Text.Trim() : _comp.Telefono = txtTel.Text.Trim() : _comp.FAX = txtFax.Text.Trim()
        _comp.Direccion = txtDir.Text.Trim() : _comp.Colonia = txtColonia.Text.Trim() : _comp.CP = txtCP.Text.Trim()
        _comp.MSKCONTB = txtMC.Text.Trim() : _comp.MSKRFC = txtMR.Text.Trim()
        _comp.Arch_Cer = txtCer.Text.Trim() : _comp.Arch_Key = txtKey.Text.Trim() : _comp.Arch_Psw = txtPsw.Text.Trim()
        _comp.Id_Usuario = If(AppState.Usuario?.IdUsuario, _comp.Id_Usuario)
        Try
            Cursor = Cursors.WaitCursor
            Admin.ActualizarCompania(_comp)
            CargarEmpresa(_comp.Id_Compania)
            Estado("Configuración guardada.")
        Catch ex As Exception
            MessageBox.Show("Error al guardar: " & ex.Message, "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Lookups País → Estado → Ciudad ───────────────────────────────
    Private Sub OnBuscarPais(sender As Object, e As EventArgs)
        Using dlg As New frmLookup("Seleccionar país", Admin.ListarPaises(), {("ID_pais", "#", 60), ("N_Pais", "País", 0)}, "ID_pais", _comp.Id_Pais)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim p = TryCast(dlg.Seleccion, Pais)
                If p IsNot Nothing Then
                    _comp.Id_Pais = p.ID_pais : _comp.N_Pais = p.N_Pais
                    _comp.Id_Estado = 0 : _comp.N_Estado = "" : _comp.Id_Ciudad = 0 : _comp.N_Ciudad = ""
                    txtIdPais.Text = p.ID_pais.ToString() : lblPais.Text = p.N_Pais
                    txtIdEstado.Text = "0" : lblEstado.Text = "—" : txtIdCiudad.Text = "0" : lblCiudad.Text = "—"
                End If
            End If
        End Using
    End Sub

    Private Sub OnBuscarEstado(sender As Object, e As EventArgs)
        If _comp.Id_Pais <= 0 Then Return
        Using dlg As New frmLookup("Seleccionar estado", Admin.ListarEstados(_comp.Id_Pais), {("ID_Estado", "#", 60), ("N_Estado", "Estado", 0)}, "ID_Estado", _comp.Id_Estado)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim s = TryCast(dlg.Seleccion, EstadoGeo)
                If s IsNot Nothing Then
                    _comp.Id_Estado = s.ID_Estado : _comp.N_Estado = s.N_Estado : _comp.Id_Ciudad = 0 : _comp.N_Ciudad = ""
                    txtIdEstado.Text = s.ID_Estado.ToString() : lblEstado.Text = s.N_Estado : txtIdCiudad.Text = "0" : lblCiudad.Text = "—"
                End If
            End If
        End Using
    End Sub

    Private Sub OnBuscarCiudad(sender As Object, e As EventArgs)
        If _comp.Id_Estado <= 0 Then Return
        Using dlg As New frmLookup("Seleccionar ciudad", Admin.ListarCiudades(_comp.Id_Estado), {("ID_Ciudad", "#", 60), ("N_Ciudad", "Ciudad", 0)}, "ID_Ciudad", _comp.Id_Ciudad)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim ci = TryCast(dlg.Seleccion, CiudadGeo)
                If ci IsNot Nothing Then
                    _comp.Id_Ciudad = ci.ID_Ciudad : _comp.N_Ciudad = ci.N_Ciudad
                    txtIdCiudad.Text = ci.ID_Ciudad.ToString() : lblCiudad.Text = ci.N_Ciudad
                End If
            End If
        End Using
    End Sub

    ' ── Logo ─────────────────────────────────────────────────────────
    Private Sub OnLogoSeleccionar(sender As Object, e As EventArgs)
        If _comp Is Nothing OrElse Not _perm.Write Then MsgPermiso() : Return
        Using ofd As New OpenFileDialog With {.Title = "Seleccionar logo", .Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif"}
            If ofd.ShowDialog(Me) = DialogResult.OK Then
                Dim bytes = File.ReadAllBytes(ofd.FileName)
                If bytes.Length > 2 * 1024 * 1024 Then
                    MessageBox.Show("La imagen no debe superar 2 MB.", "Logo", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
                End If
                _logoPendiente = bytes
                MostrarLogo(bytes)
                Estado($"Imagen seleccionada ({bytes.Length \ 1024} KB). Pulse Guardar en base de datos.")
            End If
        End Using
    End Sub

    Private Sub OnLogoGuardar(sender As Object, e As EventArgs)
        If _comp Is Nothing OrElse _logoPendiente Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso() : Return
        Try
            Cursor = Cursors.WaitCursor
            Admin.GuardarLogo(_comp.Id_Compania, _logoPendiente)
            _logoPendiente = Nothing
            CargarLogoBd()
            Estado("Logo guardado en la base de datos.")
        Catch ex As Exception
            MessageBox.Show("Error al guardar el logo: " & ex.Message, "Logo", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnLogoQuitar(sender As Object, e As EventArgs)
        If _comp Is Nothing Then Return
        If _logoPendiente IsNot Nothing Then
            _logoPendiente = Nothing : CargarLogoBd() : Estado("Selección descartada.") : Return
        End If
        If Not _perm.Write Then MsgPermiso() : Return
        If MessageBox.Show("¿Quitar el logo de la empresa de la base de datos?", "Logo", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Cursor = Cursors.WaitCursor
            Admin.GuardarLogo(_comp.Id_Compania, Nothing)
            picLogo.Image = Nothing
            Estado("Logo eliminado.")
        Catch ex As Exception
            MessageBox.Show("Error al eliminar el logo: " & ex.Message, "Logo", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Estado visual ────────────────────────────────────────────────
    Private Sub ActualizarUi()
        Dim hay = _comp IsNot Nothing
        pnlEmpty.Visible = Not hay
        If hay Then pv.BringToFront() Else pnlEmpty.BringToFront()

        btnBuscar.Visible = Not _editando
        btnEditar.Visible = Not _editando
        btnGuardar.Visible = _editando
        btnCancelar.Visible = _editando
        btnEditar.Enabled = hay AndAlso _perm.Write
        _tipBadge()

        For Each t In {txtNombre, txtRFC, txtTel, txtFax, txtDir, txtColonia, txtCP, txtMC, txtMR, txtCer, txtKey, txtPsw}
            t.ReadOnly = Not _editando
        Next
        btnPais.Enabled = _editando
        btnEstado.Enabled = _editando AndAlso hay AndAlso _comp.Id_Pais > 0
        btnCiudad.Enabled = _editando AndAlso hay AndAlso _comp.Id_Estado > 0

        Dim puedeLogo = hay AndAlso _perm.Write
        btnLogoSel.Enabled = puedeLogo
        btnLogoGuardar.Enabled = puedeLogo AndAlso _logoPendiente IsNot Nothing
        btnLogoQuitar.Enabled = puedeLogo

        _chips.Actualizar(_perm)
    End Sub

    Private Sub _tipBadge()
        lblBadge.Visible = _editando
        lblBadge.Text = "● EDITANDO"
    End Sub

    Private Sub MsgPermiso()
        MessageBox.Show("Sin permiso de actualización (recurso 34).", "Configuración", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

End Class
