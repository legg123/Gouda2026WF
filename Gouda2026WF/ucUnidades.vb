Imports Telerik.WinControls.UI

''' <summary>
''' Módulo Catálogos → Unidades (recurso 2). Réplica de UnidadesView.vue:
''' toolbar (Buscar/Nuevo/Editar/Eliminar/Guardar), formulario ID + Abreviatura
''' + Nombre + Decimales y búsqueda por lookup. CRUD vía sp_Unidades.
''' </summary>
Public Class ucUnidades
    Inherits ucModulo

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly Green As Color = Color.FromArgb(46, 125, 50)
    Private ReadOnly Orange As Color = Color.FromArgb(230, 81, 0)
    Private ReadOnly Red As Color = Color.FromArgb(198, 40, 40)

    Private Const RECURSO As Integer = 2

    Private _unidades As New List(Of Unidad)
    Private _idx As Integer = -1
    Private _editando As Boolean = False
    Private _esNuevo As Boolean = False

    ' Seguridad
    Private _perm As New RecursoPermiso()
    Private _bloqueo As New BloqueoInfo()
    Private _registroAnterior As Integer = 0
    Private ReadOnly _tip As New ToolTip()

    ' Controles
    Private txtId, txtAbrev, txtNombre, txtDecimales As RadTextBox
    Private pnlEmpty, pnlForm, infoBar, pnlLock As Panel
    Private lblInfo, lblBadge, lblStatus, lblLock As Label
    Private _chips As ChipsPermisos
    Private btnRefrescar, btnBuscar, btnNuevo, btnEditar, btnEliminar, btnGuardar, btnCancelar As RadButton

    Public Sub New()
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(16)
        ConstruirUi()
        CargarPermisos()
        Cargar()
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

    ' ── UI ───────────────────────────────────────────────────────────
    Private Sub ConstruirUi()
        Dim card As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        AddHandler card.Paint, Sub(s, e) e.Graphics.DrawRectangle(Pens.Gainsboro, 0, 0, card.Width - 1, card.Height - 1)

        lblStatus = New Label With {.Dock = DockStyle.Bottom, .Height = 24, .BackColor = Color.FromArgb(248, 249, 250),
            .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(12, 0, 0, 0)}

        Dim body As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(24)}
        ConstruirBody(body)

        Dim tabs As New Panel With {.Dock = DockStyle.Top, .Height = 34, .BackColor = Color.FromArgb(240, 242, 245)}
        AddHandler tabs.Paint,
            Sub(s, e)
                e.Graphics.FillRectangle(New SolidBrush(Navy), 0, tabs.Height - 2, tabs.Width, 2)
                e.Graphics.FillRectangle(Brushes.White, 0, 0, 170, tabs.Height - 2)
                e.Graphics.FillRectangle(New SolidBrush(Navy), 0, 0, 170, 2)
                TextRenderer.DrawText(e.Graphics, "Datos de Unidad", New Font("Segoe UI", 9.5F, FontStyle.Bold),
                    New Rectangle(14, 0, 160, tabs.Height), Navy, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)
            End Sub

        pnlLock = New Panel With {.Dock = DockStyle.Top, .Height = 30, .BackColor = Color.FromArgb(255, 248, 225), .Visible = False}
        AddHandler pnlLock.Paint, Sub(s, e) e.Graphics.DrawLine(New Pen(Color.FromArgb(255, 204, 128)), 0, pnlLock.Height - 1, pnlLock.Width, pnlLock.Height - 1)
        lblLock = New Label With {.Dock = DockStyle.Fill, .ForeColor = Color.FromArgb(230, 81, 0),
            .Font = New Font("Segoe UI", 8.75F, FontStyle.Bold), .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)}
        pnlLock.Controls.Add(lblLock)

        Dim toolbar = ConstruirToolbar()

        card.Controls.Add(body)
        card.Controls.Add(tabs)
        card.Controls.Add(pnlLock)
        card.Controls.Add(toolbar)
        card.Controls.Add(lblStatus)
        Controls.Add(card)
    End Sub

    Private Function ConstruirToolbar() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Color.FromArgb(244, 246, 248), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)

        lblBadge = New Label With {.Dock = DockStyle.Right, .Width = 130, .TextAlign = ContentAlignment.MiddleCenter,
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold), .ForeColor = Orange, .Visible = False}
        _chips = New ChipsPermisos()

        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.Transparent}
        btnRefrescar = Boton("Releer", "default", AddressOf OnRefrescar)
        btnBuscar = Boton("Buscar", "accent", AddressOf OnBuscar)
        btnNuevo = Boton("Nuevo", "green", AddressOf OnNuevo)
        btnEditar = Boton("Editar", "orange", AddressOf OnEditar)
        btnEliminar = Boton("Eliminar", "red", AddressOf OnEliminar)
        btnGuardar = Boton("Guardar", "green", AddressOf OnGuardar)
        btnCancelar = Boton("Cancelar", "red", AddressOf OnCancelar)
        Dim btnCerrar = Boton("Cerrar", "red", Sub() SolicitarCierre())
        flow.Controls.AddRange({btnRefrescar, btnBuscar, Sep(), btnNuevo, btnEditar, btnEliminar, btnGuardar, btnCancelar, Sep(), btnCerrar})

        bar.Controls.Add(flow)
        bar.Controls.Add(lblBadge)
        bar.Controls.Add(_chips)
        Return bar
    End Function

    Private Sub ConstruirBody(body As Panel)
        pnlEmpty = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        Dim lblEmpty As New Label With {.Dock = DockStyle.Top, .Height = 80, .ForeColor = Color.FromArgb(150, 150, 150),
            .Font = New Font("Segoe UI", 10.5F), .TextAlign = ContentAlignment.MiddleCenter,
            .Text = "Use Buscar para seleccionar una unidad, o pulse Nuevo."}
        Dim btnEmptyBuscar = Boton("Buscar Unidad", "accent", AddressOf OnBuscar, 160)
        Dim wrap As New Panel With {.Dock = DockStyle.Top, .Height = 44}
        AddHandler wrap.Resize, Sub() btnEmptyBuscar.Left = (wrap.Width - btnEmptyBuscar.Width) \ 2
        wrap.Controls.Add(btnEmptyBuscar)
        pnlEmpty.Controls.Add(wrap)
        pnlEmpty.Controls.Add(lblEmpty)

        pnlForm = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Visible = False}

        pnlForm.Controls.Add(Etiqueta("ID", 18, 8, 90))
        txtId = Caja(18, 28, 90) : txtId.ReadOnly = True
        pnlForm.Controls.Add(txtId)

        pnlForm.Controls.Add(Etiqueta("ABREVIATURA *", 124, 8, 120))
        txtAbrev = Caja(124, 28, 120) : txtAbrev.MaxLength = 50
        pnlForm.Controls.Add(txtAbrev)

        pnlForm.Controls.Add(Etiqueta("NOMBRE DE UNIDAD *", 256, 8, 300))
        txtNombre = Caja(256, 28, 300) : txtNombre.MaxLength = 100
        AddHandler txtNombre.KeyDown, Sub(s, e)
                                          If e.KeyCode = Keys.Enter AndAlso _editando Then e.Handled = True : OnGuardar(Nothing, Nothing)
                                      End Sub
        pnlForm.Controls.Add(txtNombre)

        pnlForm.Controls.Add(Etiqueta("DECIMALES", 568, 8, 80))
        txtDecimales = Caja(568, 28, 80)
        pnlForm.Controls.Add(txtDecimales)

        infoBar = New Panel With {.Location = New Point(18, 76), .Size = New Size(560, 34), .BackColor = Color.FromArgb(240, 244, 248), .Visible = False}
        lblInfo = New Label With {.Dock = DockStyle.Fill, .ForeColor = Color.FromArgb(60, 60, 60), .Font = New Font("Segoe UI", 9.0F),
            .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)}
        infoBar.Controls.Add(lblInfo)
        pnlForm.Controls.Add(infoBar)

        body.Controls.Add(pnlForm)
        body.Controls.Add(pnlEmpty)
    End Sub

    ' ── Helpers UI ───────────────────────────────────────────────────
    Private Function Boton(texto As String, variante As String, handler As EventHandler, Optional ancho As Integer = 0) As RadButton
        Dim col = Navy
        Select Case variante
            Case "green" : col = Green
            Case "orange" : col = Orange
            Case "red" : col = Red
            Case "accent" : col = Navy
            Case Else : col = Color.FromArgb(90, 90, 90)
        End Select
        Dim b As New RadButton With {.Text = texto, .ForeColor = col, .Font = New Font("Segoe UI", 8.75F), .Margin = New Padding(2, 0, 2, 0)}
        If ancho > 0 Then b.AutoSize = False : b.Size = New Size(ancho, 30) Else b.AutoSize = True
        AddHandler b.Click, handler
        Return b
    End Function

    Private Function Sep() As Panel
        Return New Panel With {.Width = 9, .Height = 28, .Margin = New Padding(4, 1, 4, 1), .BackColor = Color.Transparent}
    End Function

    Private Function Etiqueta(texto As String, x As Integer, y As Integer, w As Integer) As Label
        Return New Label With {.Text = texto, .Location = New Point(x, y), .Size = New Size(w, 16),
            .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)}
    End Function

    Private Function Caja(x As Integer, y As Integer, w As Integer) As RadTextBox
        Dim t As New RadTextBox With {.Location = New Point(x, y), .Size = New Size(w, 26), .Font = New Font("Segoe UI", 10.5F)}
        Mayus.Registrar(t)
        Return t
    End Function

    ' ── Datos / lógica ───────────────────────────────────────────────
    Private Sub Cargar()
        Try
            Cursor = Cursors.WaitCursor
            _unidades = ListarUnidades()
        Catch ex As Exception
            MessageBox.Show("Error al cargar unidades: " & ex.Message, "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Error)
            _unidades = New List(Of Unidad)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub IrA(idx As Integer)
        If idx < 0 OrElse idx >= _unidades.Count Then Return
        _idx = idx
        _editando = False : _esNuevo = False
        SeleccionarRegistro(_unidades(_idx).Id_Unidad)
        ActualizarUi()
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

    Private Sub OnRefrescar(sender As Object, e As EventArgs)
        If _idx < 0 Then Return
        Dim id = _unidades(_idx).Id_Unidad
        Try
            Dim u = ObtenerUnidad(id)
            If u Is Nothing Then
                MessageBox.Show("El registro ya no existe en la base de datos.", "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Cargar() : _idx = -1 : ActualizarUi() : Return
            End If
            _unidades(_idx) = u
            _editando = False : _esNuevo = False
            ActualizarUi()
            Estado("Datos actualizados desde la base de datos.")
        Catch ex As Exception
            MessageBox.Show("Error al refrescar: " & ex.Message, "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnBuscar(sender As Object, e As EventArgs)
        Using dlg As New frmLookup("Seleccionar unidad", _unidades,
            {("Id_Unidad", "#", 60), ("N_UnidadAbr", "Abrev.", 90), ("N_Unidad", "Nombre", 0)},
            "Id_Unidad", If(_idx >= 0, _unidades(_idx).Id_Unidad, 0))
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim u = TryCast(dlg.Seleccion, Unidad)
                If u IsNot Nothing Then IrA(_unidades.FindIndex(Function(x) x.Id_Unidad = u.Id_Unidad))
            End If
        End Using
    End Sub

    Private Sub OnNuevo(sender As Object, e As EventArgs)
        If Not _perm.Insert Then MessageBox.Show("Sin permiso INSERT.", "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Information) : Return
        _editando = True : _esNuevo = True
        ActualizarUi()
        txtAbrev.Focus()
    End Sub

    Private Sub OnEditar(sender As Object, e As EventArgs)
        If _idx < 0 Then Return
        If Not _perm.Write Then MessageBox.Show("Sin permiso WRITE.", "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Information) : Return
        If _bloqueo.Bloqueado Then Return
        _editando = True : _esNuevo = False
        ActualizarUi()
        txtAbrev.Focus()
    End Sub

    Private Sub OnCancelar(sender As Object, e As EventArgs)
        _editando = False : _esNuevo = False
        If _idx >= 0 Then IrA(_idx) Else ActualizarUi()
    End Sub

    Private Sub OnGuardar(sender As Object, e As EventArgs)
        Dim abrev = txtAbrev.Text.Trim(), nombre = txtNombre.Text.Trim()
        If abrev = "" OrElse nombre = "" Then
            MessageBox.Show("Abreviatura y nombre son requeridos.", "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Dim dec As Integer
        If Not Integer.TryParse(txtDecimales.Text.Trim(), dec) Then dec = 2
        Dim u As New Unidad With {.N_UnidadAbr = abrev, .N_Unidad = nombre, .Decimales = dec}
        Try
            Cursor = Cursors.WaitCursor
            If _esNuevo Then
                Dim nuevoId = CrearUnidad(u)
                Cargar()
                IrA(_unidades.FindIndex(Function(x) x.Id_Unidad = nuevoId))
                Estado("Unidad creada.")
            Else
                u.Id_Unidad = _unidades(_idx).Id_Unidad
                ActualizarUnidad(u)
                Cargar()
                IrA(_unidades.FindIndex(Function(x) x.Id_Unidad = u.Id_Unidad))
                Estado("Unidad actualizada.")
            End If
        Catch ex As Exception
            MessageBox.Show("Error al guardar: " & ex.Message, "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnEliminar(sender As Object, e As EventArgs)
        If _idx < 0 Then Return
        If Not _perm.Delete Then MessageBox.Show("Sin permiso DELETE.", "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Information) : Return
        If _bloqueo.Bloqueado Then Return
        Dim u = _unidades(_idx)
        If MessageBox.Show($"¿Eliminar ""{u.N_Unidad}""?", "Unidades", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Cursor = Cursors.WaitCursor
            If EliminarUnidad(u.Id_Unidad) Then
                Cargar()
                If _unidades.Count > 0 Then IrA(Math.Min(_idx, _unidades.Count - 1)) Else _idx = -1 : ActualizarUi()
                Estado("Unidad eliminada.")
            Else
                MessageBox.Show("La unidad tiene productos asociados y no puede eliminarse.", "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            End If
        Catch ex As Exception
            MessageBox.Show("Error al eliminar: " & ex.Message, "Unidades", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Refresco de estado visual ────────────────────────────────────
    Private Sub ActualizarUi()
        Dim hay = _idx >= 0 AndAlso _idx < _unidades.Count
        pnlForm.Visible = _editando OrElse hay
        pnlEmpty.Visible = Not (_editando OrElse hay)

        btnRefrescar.Visible = Not _editando
        btnBuscar.Visible = Not _editando
        btnNuevo.Visible = Not _editando
        btnEditar.Visible = Not _editando
        btnEliminar.Visible = Not _editando
        btnGuardar.Visible = _editando
        btnCancelar.Visible = _editando

        Dim bloqueado = _bloqueo.Bloqueado
        btnNuevo.Enabled = _perm.Insert
        btnRefrescar.Enabled = hay
        btnEditar.Enabled = hay AndAlso _perm.Write AndAlso Not bloqueado
        btnEliminar.Enabled = hay AndAlso _perm.Delete AndAlso Not bloqueado

        _tip.SetToolTip(btnNuevo, If(_perm.Insert, "Nuevo", "Sin permiso INSERT"))
        _tip.SetToolTip(btnEditar, If(Not _perm.Write, "Sin permiso WRITE", If(bloqueado, "Registro bloqueado", "Editar")))
        _tip.SetToolTip(btnEliminar, If(Not _perm.Delete, "Sin permiso DELETE", If(bloqueado, "Registro bloqueado", "Eliminar")))

        _chips.Actualizar(_perm)

        pnlLock.Visible = bloqueado
        If bloqueado Then
            lblLock.Text = "🔒  Registro bloqueado — en uso por " &
                If(String.IsNullOrEmpty(_bloqueo.N_Usuario), _bloqueo.Id_Usuario, _bloqueo.N_Usuario)
        End If

        lblBadge.Visible = _editando
        lblBadge.Text = If(_esNuevo, "● NUEVO REGISTRO", "● EDITANDO")

        Dim soloLectura = Not _editando
        txtAbrev.ReadOnly = soloLectura : txtNombre.ReadOnly = soloLectura : txtDecimales.ReadOnly = soloLectura

        If _esNuevo Then
            txtId.Text = "Auto"
            If Not (_idx >= 0 AndAlso _editando) Then
                txtAbrev.Text = "" : txtNombre.Text = "" : txtDecimales.Text = "2"
            End If
        ElseIf hay Then
            Dim u = _unidades(_idx)
            txtId.Text = u.Id_Unidad.ToString() : txtAbrev.Text = u.N_UnidadAbr : txtNombre.Text = u.N_Unidad : txtDecimales.Text = u.Decimales.ToString()
        End If

        infoBar.Visible = (Not _editando) AndAlso hay
        If infoBar.Visible Then
            Dim u = _unidades(_idx)
            Dim estado = If(bloqueado, "🔒 En uso por: " & If(String.IsNullOrEmpty(_bloqueo.N_Usuario), _bloqueo.Id_Usuario, _bloqueo.N_Usuario), "✓ Disponible")
            lblInfo.Text = $"ID: {u.Id_Unidad}      {u.N_UnidadAbr} — {u.N_Unidad}      Decimales: {u.Decimales}      {estado}"
        End If

        Estado($"{_unidades.Count} unidades.")
    End Sub

    Private Sub Estado(msg As String)
        lblStatus.Text = msg
    End Sub

End Class
