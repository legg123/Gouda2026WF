Imports Telerik.WinControls.UI

''' <summary>
''' Pantalla principal. Shell (RadForm) con barra lateral (ucSidebar), barra
''' superior con usuario/cierre de sesión y área de contenido que aloja el
''' Dashboard u otros módulos.
''' </summary>
Public Class frmPrincipal
    Inherits RadForm

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly ContentBg As Color = Color.FromArgb(245, 247, 250)
    Private ReadOnly fTitle As New Font("Segoe UI", 11.5F, FontStyle.Bold)
    Private ReadOnly fAvatar As New Font("Segoe UI", 8.0F, FontStyle.Bold)

    Private sidebar As ucSidebar
    Private pnlContent As Panel
    Private lblTitle As Label
    ' Módulos abiertos en caché (ruta → control). Se mantienen vivos al cambiar de pantalla.
    Private ReadOnly _abiertos As New Dictionary(Of String, Control)
    ' Título por ruta (para la barra superior al regresar).
    Private ReadOnly _titulos As New Dictionary(Of String, String)
    ' Orden de activación (MRU): el último es el más reciente (el del frente).
    Private ReadOnly _mru As New List(Of String)

    Public Property ReLogin As Boolean

    Public Sub New()
        InitializeComponent()
        ConstruirUi()
    End Sub

    Private Sub ConstruirUi()
        Text = "Gouda Web"
        WindowState = FormWindowState.Maximized
        MinimumSize = New Size(980, 620)
        BackColor = ContentBg
        StartPosition = FormStartPosition.CenterScreen

        Dim pnlMain As New Panel With {.Dock = DockStyle.Fill}
        pnlContent = New Panel With {.Dock = DockStyle.Fill, .BackColor = ContentBg, .AutoScroll = True}
        Dim pnlTopbar = ConstruirTopbar()
        pnlMain.Controls.Add(pnlContent)
        pnlMain.Controls.Add(pnlTopbar)

        sidebar = New ucSidebar With {.Dock = DockStyle.Left}
        AddHandler sidebar.NavSelected, AddressOf Navegar

        Controls.Add(pnlMain)
        Controls.Add(sidebar)

        Navegar("/dashboard", "Dashboard")
    End Sub

    Private Function ConstruirTopbar() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 54, .BackColor = Color.White}
        AddHandler bar.Paint,
            Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)

        lblTitle = New Label With {
            .Dock = DockStyle.Fill, .Font = fTitle, .ForeColor = Navy,
            .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(20, 0, 0, 0),
            .Text = "Gouda Web"}

        Dim pnlUser As New Panel With {.Dock = DockStyle.Right, .Width = 240, .Cursor = Cursors.Hand}
        Dim tip As New ToolTip() : tip.SetToolTip(pnlUser, "Cerrar sesión")

        Dim avatar As New Panel With {.Size = New Size(32, 32), .Location = New Point(8, 11), .BackColor = Color.White}
        AddHandler avatar.Paint,
            Sub(s, e)
                e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
                Using b As New SolidBrush(Navy) : e.Graphics.FillEllipse(b, 0, 0, 31, 31) : End Using
                TextRenderer.DrawText(e.Graphics, AppState.Usuario.Iniciales, fAvatar,
                    New Rectangle(0, 0, 32, 32), Color.White,
                    TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
            End Sub

        Dim lblName As New Label With {
            .Text = AppState.Usuario.NUsuario, .Font = New Font("Segoe UI", 9.0F),
            .ForeColor = Color.FromArgb(85, 85, 85), .Location = New Point(48, 0),
            .Size = New Size(118, 54), .TextAlign = ContentAlignment.MiddleLeft, .AutoEllipsis = True}
        Dim btnSalir As New RadButton With {.Text = "Salir", .Location = New Point(172, 12), .Size = New Size(60, 30)}
        AddHandler btnSalir.Click, AddressOf OnLogout

        pnlUser.Controls.Add(lblName)
        pnlUser.Controls.Add(avatar)
        pnlUser.Controls.Add(btnSalir)
        For Each c As Control In New Control() {avatar, lblName}
            AddHandler c.Click, AddressOf OnLogout
        Next

        bar.Controls.Add(lblTitle)
        bar.Controls.Add(pnlUser)
        Return bar
    End Function

    ' ── Navegación ───────────────────────────────────────────────────
    ''' <summary>
    ''' Muestra el módulo de la ruta. Si ya está abierto, lo reactiva conservando
    ''' su último estado; si no, lo crea y lo agrega a la caché (no se cierra al
    ''' cambiar de pantalla — solo con su botón "Cerrar").
    ''' </summary>
    Private Sub Navegar(ruta As String, titulo As String)
        lblTitle.Text = titulo
        If sidebar IsNot Nothing Then sidebar.SetActive(ruta)
        pnlContent.SuspendLayout()

        For Each c In _abiertos.Values
            c.Visible = False
        Next

        Dim ctrl As Control = Nothing
        If Not _abiertos.TryGetValue(ruta, ctrl) Then
            ctrl = CrearModulo(ruta, titulo)
            ctrl.Dock = DockStyle.Fill
            Dim m = TryCast(ctrl, ucModulo)
            If m IsNot Nothing Then
                m.Ruta = ruta : m.Titulo = titulo
                AddHandler m.CerrarSolicitado, AddressOf OnCerrarModulo
            End If
            _abiertos(ruta) = ctrl
            pnlContent.Controls.Add(ctrl)
        End If

        ctrl.Visible = True
        ctrl.BringToFront()
        pnlContent.ResumeLayout()

        ' Actualiza el orden de activación (MRU): la ruta pasa al frente.
        _titulos(ruta) = titulo
        _mru.Remove(ruta)
        _mru.Add(ruta)
    End Sub

    Private Function CrearModulo(ruta As String, titulo As String) As Control
        Select Case ruta
            Case "/dashboard"
                Dim d As New ucDashboard()
                AddHandler d.AbrirModulo, AddressOf Navegar
                Return d
            Case "/catalogos/familias"
                Return New ucFamilias()
            Case "/catalogos/unidades"
                Return New ucUnidades()
            Case "/catalogos/productos"
                Return New ucProductos()
            Case "/admin/apariencia"
                Return New ucApariencia()
            Case "/admin/usuarios"
                Return New ucUsuarios()
            Case "/admin/configuracion"
                Return New ucConfiguracion()
            Case "/admin/auditoria"
                Return New ucAuditoria()
            Case Else
                Return Placeholder(titulo)
        End Select
    End Function

    ''' <summary>
    ''' Cierra por completo un módulo (libera su registro en Dispose) y regresa
    ''' al módulo previo según el orden de activación (MRU); si no hay, al Dashboard.
    ''' </summary>
    Private Sub OnCerrarModulo(modulo As ucModulo)
        Dim ruta = modulo.Ruta
        _abiertos.Remove(ruta)
        _mru.Remove(ruta)
        _titulos.Remove(ruta)
        RemoveHandler modulo.CerrarSolicitado, AddressOf OnCerrarModulo
        pnlContent.Controls.Remove(modulo)
        modulo.Dispose()

        If _mru.Count > 0 Then
            Dim previa = _mru(_mru.Count - 1)
            Navegar(previa, If(_titulos.ContainsKey(previa), _titulos(previa), previa))
        Else
            Navegar("/dashboard", "Dashboard")
        End If
    End Sub

    Private Function Placeholder(titulo As String) As Control
        Dim p As New Panel With {.Dock = DockStyle.Fill, .BackColor = ContentBg}
        p.Controls.Add(New Label With {
            .Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 13.0F),
            .ForeColor = Color.FromArgb(130, 130, 130), .TextAlign = ContentAlignment.MiddleCenter,
            .Text = titulo & Environment.NewLine & "Módulo en construcción"})
        Return p
    End Function

    Private Sub OnLogout(sender As Object, e As EventArgs)
        If MessageBox.Show("¿Cerrar la sesión actual?", "Gouda Web",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            ReLogin = True
            AppState.Usuario = Nothing
            Close()
        End If
    End Sub

End Class
