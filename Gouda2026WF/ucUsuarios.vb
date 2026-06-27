Imports Telerik.WinControls.UI

''' <summary>
''' Administración → Usuarios del Sistema (recurso 33). Réplica de UsuariosView.vue
''' con 6 pestañas: Datos del Usuario, Tipo Recurso, Recursos, Permisos,
''' Permisos x Usuario (matriz) y Sesiones Activas.
''' </summary>
Public Class ucUsuarios
    Inherits ucModulo

    Private Const RECURSO As Integer = 33
    Private _perm As New RecursoPermiso()

    ' Usuarios (tab 0)
    Private _usuarios As New List(Of Usuario)
    Private _idx As Integer = -1
    Private _editando, _esNuevo As Boolean
    Private _tipos As New List(Of RecTipo)

    ' Toolbar
    Private btnBuscar, btnNuevo, btnEditar, btnPassword, btnGuardar, btnCancelar As RadButton
    Private _chips As ChipsPermisos
    Private lblBadge As Label

    ' Tabs
    Private pv As RadPageView
    Private pagPermUsr, pagSesiones As RadPageViewPage

    ' Tab 0
    Private txtId, txtNombre, txtPuesto, txtCedula, txtUsasql, txtPwssql, txtPassword As RadTextBox
    Private chkActivo As RadCheckBox
    Private pnlForm0, pnlEmpty0, infoBar0 As Panel
    Private lblInfo0, lblSecPass As Label

    ' Grids
    Private gridTipos, gridRecursos, gridPermisos, gridMatriz, gridSesiones As RadGridView
    Private btnRecNuevo, btnRecEditar, btnRecEliminar As RadButton
    Private _matrizUsuario As String = ""
    Private _suppressMatriz As Boolean
    Private WithEvents tmrSes As New Timer() With {.Interval = 30000}

    Public Sub New()
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(16)
        CargarPermisos()
        ConstruirUi()
        CargarCatalogos()
        CargarUsuarios()
        ActualizarUi()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then tmrSes.Stop()
        MyBase.Dispose(disposing)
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

        Dim status As New Label With {.Dock = DockStyle.Bottom, .Height = 24, .BackColor = Color.FromArgb(248, 249, 250),
            .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(12, 0, 0, 0)}
        _status = status

        pv = New RadPageView With {.Dock = DockStyle.Fill}
        AddHandler pv.SelectedPageChanged, AddressOf Pv_SelectedPageChanged
        ConstruirPaginas()

        Dim toolbar = ConstruirToolbar()

        card.Controls.Add(pv)
        card.Controls.Add(toolbar)
        card.Controls.Add(status)
        Controls.Add(card)
    End Sub

    Private Function ConstruirToolbar() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Color.FromArgb(244, 246, 248), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)

        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.Transparent}
        btnBuscar = BotonTool("Buscar", Navy, AddressOf OnBuscar)
        btnNuevo = BotonTool("Nuevo", VerdeC, AddressOf OnNuevo)
        btnEditar = BotonTool("Editar", NaranjaC, AddressOf OnEditar)
        btnPassword = BotonTool("Contraseña", Navy, AddressOf OnPassword)
        btnGuardar = BotonTool("Guardar", VerdeC, AddressOf OnGuardar)
        btnCancelar = BotonTool("Cancelar", RojoC, AddressOf OnCancelar)
        lblBadge = New Label With {.AutoSize = True, .ForeColor = NaranjaC, .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .Margin = New Padding(8, 8, 2, 2), .Visible = False}
        flow.Controls.AddRange({btnBuscar, SepTool(), btnNuevo, btnEditar, btnPassword, btnGuardar, btnCancelar,
                                SepTool(), BotonTool("Cerrar", RojoC, Sub() SolicitarCierre()), lblBadge})
        _chips = New ChipsPermisos()
        bar.Controls.Add(flow)
        bar.Controls.Add(_chips)
        Return bar
    End Function

    ' ── Páginas ──────────────────────────────────────────────────────
    Private Sub ConstruirPaginas()
        ' Tab 0
        Dim p0 As New RadPageViewPage("Datos del Usuario")
        ConstruirPagina0(p0)
        pv.Pages.Add(p0)

        ' Tab 1: Tipo Recurso
        Dim p1 As New RadPageViewPage("Tipo Recurso")
        gridTipos = NuevoGrid()
        gridTipos.Columns.Add(ColTexto("Id_Tipo", "ID", 70))
        gridTipos.Columns.Add(ColTexto("Nombre", "Nombre", 180))
        gridTipos.Columns.Add(ColTexto("Descripcion", "Descripción", 0))
        p1.Controls.Add(gridTipos)
        p1.Controls.Add(BannerInfo("Catálogo de solo consulta — tabla REC_TIPO"))
        pv.Pages.Add(p1)

        ' Tab 2: Recursos (CRUD)
        Dim p2 As New RadPageViewPage("Recursos")
        gridRecursos = NuevoGrid()
        gridRecursos.Columns.Add(ColTexto("Id_Recurso", "ID", 60))
        gridRecursos.Columns.Add(ColTexto("N_Tipo", "Tipo", 120))
        gridRecursos.Columns.Add(ColTexto("Nombre", "Nombre (clave)", 180))
        gridRecursos.Columns.Add(ColTexto("Descripcion", "Descripción", 0))
        gridRecursos.Columns.Add(ColTexto("Param1", "P1", 70))
        gridRecursos.Columns.Add(ColTexto("Param2", "P2", 70))
        gridRecursos.Columns.Add(ColTexto("Param3", "P3", 70))
        AddHandler gridRecursos.CellDoubleClick, Sub(s, e) OnRecEditar(Nothing, Nothing)
        p2.Controls.Add(gridRecursos)
        p2.Controls.Add(SubToolbarRecursos())
        pv.Pages.Add(p2)

        ' Tab 3: Permisos (catálogo)
        Dim p3 As New RadPageViewPage("Permisos")
        gridPermisos = NuevoGrid()
        gridPermisos.Columns.Add(ColTexto("Id_Permiso", "ID", 70))
        gridPermisos.Columns.Add(ColTexto("Nombre", "Nombre del permiso", 0))
        p3.Controls.Add(gridPermisos)
        p3.Controls.Add(BannerInfo("Catálogo de solo consulta — tabla REC_PERMISO"))
        pv.Pages.Add(p3)

        ' Tab 4: Permisos x Usuario (matriz)
        pagPermUsr = New RadPageViewPage("Permisos x Usuario")
        gridMatriz = NuevoGrid()
        gridMatriz.ReadOnly = False
        gridMatriz.Columns.Add(ColTexto("Id_Recurso", "#", 50))
        gridMatriz.Columns.Add(ColTexto("Nombre", "Recurso", 160))
        gridMatriz.Columns.Add(ColTexto("Descripcion", "Descripción", 0))
        For Each c In {("Read", "READ"), ("Write", "WRITE"), ("Delete", "DELETE"), ("Insert", "INSERT"), ("Autoriza", "AUTORIZA")}
            gridMatriz.Columns.Add(New GridViewCheckBoxColumn(c.Item1) With {.HeaderText = c.Item2, .FieldName = c.Item1, .Width = 86, .MaxWidth = 86})
        Next
        For Each col As GridViewDataColumn In gridMatriz.Columns
            col.ReadOnly = Not (TypeOf col Is GridViewCheckBoxColumn)
        Next
        AddHandler gridMatriz.CellValueChanged, AddressOf Matriz_CellValueChanged
        pagPermUsr.Controls.Add(gridMatriz)
        pagPermUsr.Controls.Add(BannerInfo("Marque/desmarque para asignar permisos al usuario seleccionado (REC_PERMISORECURSO)."))
        pv.Pages.Add(pagPermUsr)

        ' Tab 5: Sesiones Activas
        pagSesiones = New RadPageViewPage("Sesiones Activas")
        gridSesiones = NuevoGrid()
        gridSesiones.Columns.Add(ColTexto("Id_Sesion", "#", 50))
        gridSesiones.Columns.Add(ColTexto("Id_Usuario", "ID / Login", 110))
        gridSesiones.Columns.Add(ColTexto("N_Usuario", "Nombre", 0))
        gridSesiones.Columns.Add(New GridViewDateTimeColumn("Fecha_Login") With {.HeaderText = "Conectado desde", .FieldName = "Fecha_Login", .FormatString = "{0:dd/MM/yyyy HH:mm}", .Width = 140})
        gridSesiones.Columns.Add(New GridViewDateTimeColumn("Ultima_Act") With {.HeaderText = "Última actividad", .FieldName = "Ultima_Act", .FormatString = "{0:dd/MM/yyyy HH:mm}", .Width = 140})
        gridSesiones.Columns.Add(ColTexto("IP", "IP", 120))
        pagSesiones.Controls.Add(gridSesiones)
        pagSesiones.Controls.Add(SubToolbarSesiones())
        pv.Pages.Add(pagSesiones)
    End Sub

    Private Sub ConstruirPagina0(p As RadPageViewPage)
        pnlEmpty0 = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        Dim lblE As New Label With {.Dock = DockStyle.Top, .Height = 70, .ForeColor = Color.Gray,
            .Font = New Font("Segoe UI", 10.5F), .TextAlign = ContentAlignment.MiddleCenter,
            .Text = "Use Buscar para seleccionar un usuario, o pulse Nuevo."}
        pnlEmpty0.Controls.Add(lblE)

        pnlForm0 = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20), .Visible = False, .AutoScroll = True}

        txtId = Campo(pnlForm0, "ID / LOGIN", 16, 12, 160)
        txtNombre = Campo(pnlForm0, "NOMBRE COMPLETO", 192, 12, 330)
        chkActivo = New RadCheckBox With {.Text = "Activo", .Location = New Point(540, 34)}
        pnlForm0.Controls.Add(chkActivo)
        txtPuesto = Campo(pnlForm0, "PUESTO", 16, 64, 240)
        txtCedula = Campo(pnlForm0, "CÉDULA / RFC", 272, 64, 200)

        pnlForm0.Controls.Add(Seccion("ACCESO SQL SERVER", 120))
        txtUsasql = Campo(pnlForm0, "USUARIO SQL", 16, 144, 240)
        txtPwssql = Campo(pnlForm0, "PASSWORD SQL", 272, 144, 200)
        txtPwssql.PasswordChar = "●"c

        lblSecPass = Seccion("CONTRASEÑA WEB (solo alta)", 200)
        pnlForm0.Controls.Add(lblSecPass)
        txtPassword = Campo(pnlForm0, "CONTRASEÑA", 16, 224, 240)
        txtPassword.PasswordChar = "●"c

        infoBar0 = New Panel With {.Location = New Point(16, 276), .Size = New Size(640, 32), .BackColor = Color.FromArgb(240, 244, 248), .Visible = False}
        lblInfo0 = New Label With {.Dock = DockStyle.Fill, .ForeColor = Color.FromArgb(60, 60, 60), .Font = New Font("Segoe UI", 9.0F),
            .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)}
        infoBar0.Controls.Add(lblInfo0)
        pnlForm0.Controls.Add(infoBar0)

        p.Controls.Add(pnlForm0)
        p.Controls.Add(pnlEmpty0)
    End Sub

    Private Function SubToolbarRecursos() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 40, .BackColor = Color.White, .Padding = New Padding(8, 6, 8, 6)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.Transparent}
        btnRecNuevo = BotonTool("Nuevo", VerdeC, AddressOf OnRecNuevo)
        btnRecEditar = BotonTool("Editar", NaranjaC, AddressOf OnRecEditar)
        btnRecEliminar = BotonTool("Eliminar", RojoC, AddressOf OnRecEliminar)
        flow.Controls.AddRange({btnRecNuevo, btnRecEditar, btnRecEliminar})
        bar.Controls.Add(flow)
        Return bar
    End Function

    Private Function SubToolbarSesiones() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 40, .BackColor = Color.White, .Padding = New Padding(8, 6, 8, 6)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)
        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.Transparent}
        flow.Controls.Add(BotonTool("Actualizar", Navy, Sub() CargarSesiones()))
        flow.Controls.Add(BotonTool("Forzar cierre", RojoC, AddressOf OnForzarCierre))
        flow.Controls.Add(BotonTool("Limpiar historial", GrisC, AddressOf OnLimpiarHistorial))
        bar.Controls.Add(flow)
        Return bar
    End Function

    ' ── Helpers de grid/layout ───────────────────────────────────────
    Private Function NuevoGrid() As RadGridView
        Dim g As New RadGridView()
        GridBase.Configurar(g)
        Return g
    End Function

    Private Function ColTexto(campo As String, titulo As String, ancho As Integer) As GridViewTextBoxColumn
        Return GridBase.ColTxt(campo, titulo, ancho, fijo:=True)
    End Function

    Private Function BannerInfo(t As String) As Panel
        Dim p As New Panel With {.Dock = DockStyle.Top, .Height = 30, .BackColor = Color.FromArgb(227, 242, 253)}
        p.Controls.Add(New Label With {.Dock = DockStyle.Fill, .Text = "  " & t, .ForeColor = Color.FromArgb(13, 60, 110),
            .Font = New Font("Segoe UI", 8.5F), .TextAlign = ContentAlignment.MiddleLeft})
        Return p
    End Function

    Private Function Seccion(t As String, y As Integer) As Label
        Return New Label With {.Text = t, .Location = New Point(16, y), .AutoSize = True,
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(120, 120, 120)}
    End Function

    Private Function Campo(host As Panel, etiqueta As String, x As Integer, y As Integer, w As Integer) As RadTextBox
        host.Controls.Add(New Label With {.Text = etiqueta, .Location = New Point(x, y), .AutoSize = True,
            .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)})
        Dim t As New RadTextBox With {.Location = New Point(x, y + 18), .Size = New Size(w, 24), .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(t)
        host.Controls.Add(t)
        Return t
    End Function

    ' ── Catálogos / carga ────────────────────────────────────────────
    Private Sub CargarCatalogos()
        Try
            Cursor = Cursors.WaitCursor
            _tipos = Admin.GetTipos()
            gridTipos.DataSource = _tipos
            gridPermisos.DataSource = Admin.GetPermisosCatalogo()
            gridRecursos.DataSource = Admin.GetRecursos()
        Catch ex As Exception
            Estado("Error al cargar catálogos: " & ex.Message)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub CargarUsuarios()
        Try
            Cursor = Cursors.WaitCursor
            _usuarios = Admin.ListarUsuarios()
            If _usuarios.Count > 0 AndAlso _idx < 0 Then IrA(0)
            Estado($"{_usuarios.Count} usuarios.")
        Catch ex As Exception
            MessageBox.Show("Error al cargar usuarios: " & ex.Message, "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub IrA(idx As Integer)
        If idx < 0 OrElse idx >= _usuarios.Count Then Return
        _idx = idx
        _editando = False : _esNuevo = False
        CargarMatriz(_usuarios(idx).Id_Usuario)
        ActualizarUi()
    End Sub

    Private Function UsuarioActual() As Usuario
        Return If(_idx >= 0 AndAlso _idx < _usuarios.Count, _usuarios(_idx), Nothing)
    End Function

    ' ── Acciones usuario ─────────────────────────────────────────────
    Private Sub OnBuscar(sender As Object, e As EventArgs)
        Using dlg As New frmLookup("Seleccionar usuario", _usuarios,
            {("Id_Usuario", "ID/Login", 120), ("N_Usuario", "Nombre", 0), ("Puesto", "Puesto", 150)},
            "Id_Usuario", UsuarioActual()?.Id_Usuario)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Dim u = TryCast(dlg.Seleccion, Usuario)
                If u IsNot Nothing Then IrA(_usuarios.FindIndex(Function(x) x.Id_Usuario = u.Id_Usuario))
            End If
        End Using
    End Sub

    Private Sub OnNuevo(sender As Object, e As EventArgs)
        If Not _perm.Insert Then MsgPermiso("INSERT") : Return
        _editando = True : _esNuevo = True
        ActualizarUi()
        txtId.Focus()
    End Sub

    Private Sub OnEditar(sender As Object, e As EventArgs)
        If UsuarioActual() Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso("WRITE") : Return
        _editando = True : _esNuevo = False
        ActualizarUi()
        txtNombre.Focus()
    End Sub

    Private Sub OnCancelar(sender As Object, e As EventArgs)
        _editando = False : _esNuevo = False
        If _idx >= 0 Then IrA(_idx) Else ActualizarUi()
    End Sub

    Private Sub OnGuardar(sender As Object, e As EventArgs)
        If txtId.Text.Trim() = "" OrElse txtNombre.Text.Trim() = "" Then
            MessageBox.Show("ID y nombre son requeridos.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Dim u As New Usuario With {.Id_Usuario = txtId.Text.Trim(), .N_Usuario = txtNombre.Text.Trim(),
            .Puesto = txtPuesto.Text.Trim(), .Cedula = txtCedula.Text.Trim(), .USASQL = txtUsasql.Text.Trim(), .Activo = chkActivo.Checked}
        Try
            Cursor = Cursors.WaitCursor
            If _esNuevo Then
                If Not Admin.CrearUsuario(u, txtPassword.Text) Then
                    MessageBox.Show("Ya existe un usuario con ese ID.", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
                End If
                Estado("Usuario creado.")
            Else
                Admin.ActualizarUsuario(u)
                Estado("Usuario actualizado.")
            End If
            _usuarios = Admin.ListarUsuarios()
            IrA(_usuarios.FindIndex(Function(x) x.Id_Usuario = u.Id_Usuario))
        Catch ex As Exception
            MessageBox.Show("Error al guardar: " & ex.Message, "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnPassword(sender As Object, e As EventArgs)
        Dim u = UsuarioActual()
        If u Is Nothing Then Return
        If Not _perm.Write Then MsgPermiso("WRITE") : Return
        Dim nueva = PedirPassword(u.Id_Usuario)
        If nueva Is Nothing Then Return
        Try
            Admin.CambiarPassword(u.Id_Usuario, nueva)
            Estado($"Contraseña actualizada para {u.Id_Usuario}.")
        Catch ex As Exception
            MessageBox.Show("Error al cambiar la contraseña: " & ex.Message, "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' ── Tab Recursos ─────────────────────────────────────────────────
    Private Function RecursoSel() As RecRecurso
        Return If(gridRecursos.CurrentRow Is Nothing, Nothing, TryCast(gridRecursos.CurrentRow.DataBoundItem, RecRecurso))
    End Function

    Private Sub RecargarRecursos()
        gridRecursos.DataSource = Nothing
        gridRecursos.DataSource = Admin.GetRecursos()
    End Sub

    Private Sub OnRecNuevo(sender As Object, e As EventArgs)
        Using dlg As New frmRecurso(_tipos)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Admin.CrearRecurso(dlg.Resultado) : RecargarRecursos() : Estado("Recurso creado.")
            End If
        End Using
    End Sub

    Private Sub OnRecEditar(sender As Object, e As EventArgs)
        Dim r = RecursoSel()
        If r Is Nothing Then Return
        Using dlg As New frmRecurso(_tipos, r)
            If dlg.ShowDialog(Me) = DialogResult.OK Then
                Admin.ActualizarRecurso(dlg.Resultado) : RecargarRecursos() : Estado("Recurso actualizado.")
            End If
        End Using
    End Sub

    Private Sub OnRecEliminar(sender As Object, e As EventArgs)
        Dim r = RecursoSel()
        If r Is Nothing Then Return
        If MessageBox.Show($"¿Eliminar el recurso ""{r.Nombre}""?", "Recursos", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        If Admin.EliminarRecurso(r.Id_Recurso) Then
            RecargarRecursos() : Estado("Recurso eliminado.")
        Else
            MessageBox.Show("El recurso tiene permisos asignados y no puede eliminarse.", "Recursos", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        End If
    End Sub

    ' ── Tab Permisos x Usuario (matriz) ──────────────────────────────
    Private Sub CargarMatriz(idUsuario As String)
        _matrizUsuario = idUsuario
        Try
            _suppressMatriz = True
            gridMatriz.DataSource = Admin.GetPermisosUsuario(idUsuario)
        Catch ex As Exception
            Estado("Error al cargar permisos del usuario: " & ex.Message)
        Finally
            _suppressMatriz = False
        End Try
    End Sub

    Private Sub Matriz_CellValueChanged(sender As Object, e As GridViewCellEventArgs)
        If _suppressMatriz OrElse String.IsNullOrEmpty(_matrizUsuario) Then Return
        Dim idP = PermisoDeColumna(e.Column.Name)
        If idP = 0 Then Return
        Dim row = TryCast(e.Row.DataBoundItem, PermisoRecursoRow)
        If row Is Nothing Then Return
        If Not _perm.Write Then
            _suppressMatriz = True : CargarMatriz(_matrizUsuario) : _suppressMatriz = False
            MsgPermiso("WRITE") : Return
        End If
        Try
            Admin.TogglePermiso(_matrizUsuario, row.Id_Recurso, idP, Convert.ToBoolean(e.Value))
        Catch ex As Exception
            MessageBox.Show("Error al actualizar permiso: " & ex.Message, "Permisos", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Function PermisoDeColumna(nombre As String) As Integer
        Select Case nombre
            Case "Read" : Return 1
            Case "Write" : Return 2
            Case "Delete" : Return 3
            Case "Insert" : Return 4
            Case "Autoriza" : Return 5
            Case Else : Return 0
        End Select
    End Function

    ' ── Tab Sesiones ─────────────────────────────────────────────────
    Private Sub CargarSesiones()
        Try
            Cursor = Cursors.WaitCursor
            Dim datos = Admin.GetSesionesActivas()
            gridSesiones.DataSource = datos
            pagSesiones.Text = $"Sesiones Activas ({datos.Count})"
            Estado($"{datos.Count} sesiones activas.")
        Catch ex As Exception
            Estado("Error al cargar sesiones: " & ex.Message)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnForzarCierre(sender As Object, e As EventArgs)
        If gridSesiones.CurrentRow Is Nothing Then Return
        Dim s = TryCast(gridSesiones.CurrentRow.DataBoundItem, SesionRow)
        If s Is Nothing Then Return
        If MessageBox.Show($"¿Cerrar la sesión de ""{s.N_Usuario}""?", "Sesiones", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Admin.ForzarCierre(s.Id_Usuario) : CargarSesiones() : Estado($"Sesión de {s.N_Usuario} cerrada.")
        Catch ex As Exception
            MessageBox.Show("Error al cerrar la sesión: " & ex.Message, "Sesiones", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnLimpiarHistorial(sender As Object, e As EventArgs)
        If MessageBox.Show("¿Eliminar el historial de sesiones cerradas de más de 30 días?", "Sesiones", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        Try
            Dim n = Admin.LimpiarHistorial()
            Estado($"{n} registros eliminados.")
        Catch ex As Exception
            MessageBox.Show("Error al limpiar: " & ex.Message, "Sesiones", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub tmrSes_Tick(sender As Object, e As EventArgs) Handles tmrSes.Tick
        If pv.SelectedPage Is pagSesiones Then CargarSesiones()
    End Sub

    Private Sub Pv_SelectedPageChanged(sender As Object, e As EventArgs)
        If pv.SelectedPage Is pagSesiones Then
            CargarSesiones() : tmrSes.Start()
        Else
            tmrSes.Stop()
        End If
    End Sub

    ' ── Estado visual ────────────────────────────────────────────────
    Private Sub ActualizarUi()
        Dim hay = UsuarioActual() IsNot Nothing
        pnlForm0.Visible = _editando OrElse hay
        pnlEmpty0.Visible = Not (_editando OrElse hay)

        btnBuscar.Visible = Not _editando
        btnNuevo.Visible = Not _editando
        btnEditar.Visible = Not _editando
        btnPassword.Visible = Not _editando
        btnGuardar.Visible = _editando
        btnCancelar.Visible = _editando

        btnNuevo.Enabled = _perm.Insert
        btnEditar.Enabled = hay AndAlso _perm.Write
        btnPassword.Enabled = hay AndAlso _perm.Write

        lblBadge.Visible = _editando
        lblBadge.Text = If(_esNuevo, "● NUEVO REGISTRO", "● EDITANDO")

        _chips.Actualizar(_perm)

        ' Form
        txtId.ReadOnly = Not _esNuevo
        For Each t In {txtNombre, txtPuesto, txtCedula, txtUsasql, txtPwssql}
            t.ReadOnly = Not _editando
        Next
        chkActivo.Enabled = _editando
        lblSecPass.Visible = _esNuevo
        txtPassword.Visible = _esNuevo
        txtPassword.ReadOnly = Not _esNuevo

        If _esNuevo Then
            If Not (_idx >= 0 AndAlso _editando) Then
                txtId.Text = "" : txtNombre.Text = "" : txtPuesto.Text = "" : txtCedula.Text = ""
                txtUsasql.Text = "" : txtPwssql.Text = "" : txtPassword.Text = "" : chkActivo.Checked = True
            End If
        ElseIf hay Then
            Dim u = UsuarioActual()
            txtId.Text = u.Id_Usuario : txtNombre.Text = u.N_Usuario : txtPuesto.Text = u.Puesto
            txtCedula.Text = u.Cedula : txtUsasql.Text = u.USASQL : chkActivo.Checked = u.Activo
        End If

        infoBar0.Visible = (Not _editando) AndAlso hay
        If infoBar0.Visible Then
            Dim u = UsuarioActual()
            lblInfo0.Text = $"ID: {u.Id_Usuario}     SQL: {If(u.USASQL = "", "Sin acceso SQL", u.USASQL)}     {If(u.Activo, "✓ Activo", "✗ Inactivo")}"
        End If
    End Sub

    Private Sub MsgPermiso(p As String)
        MessageBox.Show($"Sin permiso {p} (recurso 33).", "Usuarios", MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    Private Function PedirPassword(idUsuario As String) As String
        Dim resultado As String = Nothing
        Using f As New RadForm With {.Text = "Cambiar contraseña — " & idUsuario, .ClientSize = New Size(360, 150),
                .FormBorderStyle = FormBorderStyle.FixedDialog, .StartPosition = FormStartPosition.CenterParent,
                .MaximizeBox = False, .MinimizeBox = False}
            f.Controls.Add(New Label With {.Text = "Nueva contraseña:", .Location = New Point(20, 22), .AutoSize = True, .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold)})
            Dim txt As New RadTextBox With {.Location = New Point(20, 46), .Size = New Size(320, 24), .Font = New Font("Segoe UI", 10.0F)}
            txt.PasswordChar = "●"c
            f.Controls.Add(txt)
            Dim ok As New RadButton With {.Text = "Cambiar", .ForeColor = Navy, .Location = New Point(172, 92), .Size = New Size(80, 30)}
            AddHandler ok.Click, Sub()
                                     If txt.Text.Trim() = "" Then
                                         MessageBox.Show("Ingrese una contraseña.", "Contraseña", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                                     Else
                                         resultado = txt.Text : f.DialogResult = DialogResult.OK
                                     End If
                                 End Sub
            Dim cancel As New RadButton With {.Text = "Cancelar", .Location = New Point(260, 92), .Size = New Size(80, 30)}
            AddHandler cancel.Click, Sub() f.DialogResult = DialogResult.Cancel
            f.Controls.Add(ok) : f.Controls.Add(cancel)
            If f.ShowDialog(Me) <> DialogResult.OK Then resultado = Nothing
        End Using
        Return resultado
    End Function

End Class
