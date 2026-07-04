Imports System.Drawing.Drawing2D
Imports System.IO
Imports Telerik.WinControls.UI

''' <summary>
''' Portada de la pantalla principal: carrusel de banners, saludo de
''' bienvenida y mosaico de "Accesos rápidos" a los módulos principales.
''' Al pulsar un tile se dispara AbrirModulo para navegar.
''' </summary>
Public Class ucDashboard
    Inherits UserControl

    Public Event AbrirModulo(route As String, titulo As String)

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly HeroBg As Color = Color.FromArgb(13, 27, 42)
    Private ReadOnly Gold As Color = Color.FromArgb(255, 215, 0)
    Private ReadOnly CardBg As Color = Color.White
    Private ReadOnly IconBg As Color = Color.FromArgb(235, 240, 247)

    Private ReadOnly banners As New List(Of Image)
    Private idx As Integer = 0
    Private picBanner As PictureBox
    Private WithEvents timer As New Timer()

    Public Sub New()
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(22)
        AutoScroll = True

        CargarBanners()

        ' ── Carrusel ──────────────────────────────────────────────────
        Dim hero As New Panel With {.Dock = DockStyle.Top, .Height = 300, .BackColor = HeroBg}
        picBanner = New PictureBox With {
            .Dock = DockStyle.Fill, .SizeMode = PictureBoxSizeMode.StretchImage,
            .BackColor = HeroBg, .Cursor = Cursors.Hand}
        AddHandler picBanner.Paint, AddressOf Banner_Paint
        AddHandler picBanner.MouseClick, AddressOf Banner_Click
        hero.Controls.Add(picBanner)

        Dim sp1 As New Panel With {.Dock = DockStyle.Top, .Height = 16, .BackColor = Color.Transparent}

        ' ── Bienvenida ───────────────────────────────────────────────
        Dim nombre = If(AppState.Usuario IsNot Nothing, AppState.Usuario.NUsuario, "")
        Dim lblWelcome As New Label With {
            .Dock = DockStyle.Top, .Height = 30, .BackColor = Color.Transparent,
            .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold), .ForeColor = Navy,
            .Text = $"Bienvenido, {nombre}"}
        Dim lblSub As New Label With {
            .Dock = DockStyle.Top, .Height = 22, .BackColor = Color.Transparent,
            .Font = New Font("Segoe UI", 9.5F), .ForeColor = Color.FromArgb(120, 120, 120),
            .Text = "Quesos Importados Gouda — Sistema de Gestión Empresarial"}

        Dim sp2 As New Panel With {.Dock = DockStyle.Top, .Height = 12, .BackColor = Color.Transparent}

        Dim lblAccesos As New Label With {
            .Dock = DockStyle.Top, .Height = 26, .BackColor = Color.Transparent,
            .Font = New Font("Segoe UI", 10.5F, FontStyle.Bold), .ForeColor = Color.FromArgb(70, 70, 70),
            .Text = "Accesos rápidos"}

        ' ── Mosaico de tiles ─────────────────────────────────────────
        Dim flow As New FlowLayoutPanel With {
            .Dock = DockStyle.Top, .Height = 240, .BackColor = Color.Transparent,
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = True, .AutoScroll = False}

        flow.Controls.Add(CrearTile("cart", "Ventas", "Pedidos de Venta", "Pedidos, facturas y entregas.", "/ventas/pedidos"))
        flow.Controls.Add(CrearTile("truck", "Compras", "Órdenes de Compra", "Órdenes, recepción y pagos.", "/compras/ordenes"))
        flow.Controls.Add(CrearTile("swap", "Inventarios", "Kardex de Inventario", "Traspasos y existencias.", "/inventarios/kardex"))
        flow.Controls.Add(CrearTile("tag", "Catálogos", "Catálogo de Productos", "Productos, familias y unidades.", "/catalogos/productos"))
        flow.Controls.Add(CrearTile("people", "Clientes", "Datos de Clientes", "Clientes, agentes y giros.", "/clientes/datos"))
        If AppState.Usuario IsNot Nothing AndAlso AppState.Usuario.EsAdmin Then
            flow.Controls.Add(CrearTile("settings", "Administración", "Usuarios del Sistema", "Cuentas y permisos de acceso.", "/admin/usuarios"))
        End If

        ' Orden inverso para apilar de arriba hacia abajo:
        Controls.Add(flow)
        Controls.Add(lblAccesos)
        Controls.Add(sp2)
        Controls.Add(lblSub)
        Controls.Add(lblWelcome)
        Controls.Add(sp1)
        Controls.Add(hero)

        Mostrar(0)
        timer.Interval = 5000
        timer.Start()
    End Sub

    ' ── Tiles (RadButton con icono + nombre) ─────────────────────────
    Private Function CrearTile(icon As String, titulo As String, caption As String, desc As String, route As String) As RadButton
        Dim b As New RadButton With {.Size = New Size(214, 96), .Margin = New Padding(0, 0, 14, 14),
            .Text = caption, .Image = IconoTile(icon),
            .TextImageRelation = TextImageRelation.ImageAboveText,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold)}
        AddHandler b.Click, Sub() RaiseEvent AbrirModulo(route, caption)
        Return b
    End Function

    Private Function IconoTile(nombre As String) As Bitmap
        Dim bmp As New Bitmap(30, 30)
        Using g = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Iconos.Dibujar(g, nombre, New Point(15, 15), Navy, 2.0F)
        End Using
        Return bmp
    End Function

    ' ── Carga de imágenes ───────────────────────────────────────────
    Private Sub CargarBanners()
        For Each n In {"banner1.jpg", "banner2.jpg", "banner3.jpg"}
            Dim img = CargarAsset(n)
            If img IsNot Nothing Then banners.Add(img)
        Next
    End Sub

    Private Function CargarAsset(nombre As String) As Image
        Try
            Dim p = Path.Combine(Application.StartupPath, "Assets", nombre)
            If File.Exists(p) Then
                Using fs As New FileStream(p, FileMode.Open, FileAccess.Read)
                    Return New Bitmap(fs)
                End Using
            End If
        Catch
        End Try
        Return Nothing
    End Function

    Private Sub Mostrar(i As Integer)
        If banners.Count = 0 Then Return
        idx = ((i Mod banners.Count) + banners.Count) Mod banners.Count
        picBanner.Image = banners(idx)
        picBanner.Invalidate()
    End Sub

    Private Sub timer_Tick(sender As Object, e As EventArgs) Handles timer.Tick
        Mostrar(idx + 1)
    End Sub

    ' ── Overlay del carrusel ─────────────────────────────────────────
    Private Sub Banner_Paint(sender As Object, e As PaintEventArgs)
        Dim g = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Dim w = picBanner.Width, h = picBanner.Height
        DibujarCirculoNav(g, 30, h \ 2, "‹")
        DibujarCirculoNav(g, w - 30, h \ 2, "›")
        If banners.Count > 1 Then
            Dim total = banners.Count, sep = 18
            Dim startX = w \ 2 - ((total - 1) * sep) \ 2
            Dim y = h - 18
            For i = 0 To total - 1
                Dim cx = startX + i * sep
                If i = idx Then
                    Using b As New SolidBrush(Color.White) : g.FillEllipse(b, cx - 5, y - 5, 10, 10) : End Using
                Else
                    Using p As New Pen(Color.White, 2) : g.DrawEllipse(p, cx - 5, y - 5, 10, 10) : End Using
                End If
            Next
        End If
    End Sub

    Private Sub DibujarCirculoNav(g As Graphics, cx As Integer, cy As Integer, glifo As String)
        Using b As New SolidBrush(Color.FromArgb(90, 0, 0, 0))
            g.FillEllipse(b, cx - 19, cy - 19, 38, 38)
        End Using
        TextRenderer.DrawText(g, glifo, New Font("Segoe UI", 14.0F, FontStyle.Bold),
            New Rectangle(cx - 19, cy - 20, 38, 38), Color.White,
            TextFormatFlags.HorizontalCenter Or TextFormatFlags.VerticalCenter)
    End Sub

    Private Sub Banner_Click(sender As Object, e As MouseEventArgs)
        Dim w = picBanner.Width, h = picBanner.Height
        If Distancia(e.X, e.Y, 30, h \ 2) <= 22 Then Mostrar(idx - 1) : Reiniciar() : Return
        If Distancia(e.X, e.Y, w - 30, h \ 2) <= 22 Then Mostrar(idx + 1) : Reiniciar() : Return
        If banners.Count > 1 AndAlso Math.Abs(e.Y - (h - 18)) <= 12 Then
            Dim total = banners.Count, sep = 18
            Dim startX = w \ 2 - ((total - 1) * sep) \ 2
            For i = 0 To total - 1
                If Math.Abs(e.X - (startX + i * sep)) <= 9 Then Mostrar(i) : Reiniciar() : Return
            Next
        End If
    End Sub

    Private Sub Reiniciar()
        timer.Stop() : timer.Start()
    End Sub

    Private Function Distancia(x1 As Integer, y1 As Integer, x2 As Integer, y2 As Integer) As Double
        Return Math.Sqrt((x1 - x2) ^ 2 + (y1 - y2) ^ 2)
    End Function

End Class
