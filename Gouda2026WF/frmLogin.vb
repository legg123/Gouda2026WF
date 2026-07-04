Imports System.Drawing.Drawing2D
Imports System.Threading.Tasks
Imports Telerik.WinControls.UI

''' <summary>
''' Pantalla de acceso (RadForm) estilo ONControl: fondo azul degradado,
''' logo, RadTextBox para usuario/contraseña y RadButton "Entrar".
''' Autentica contra SQL vía Db.Authenticate.
''' </summary>
Public Class frmLogin
    Inherits RadForm

    Private ReadOnly BlueLight As Color = Color.FromArgb(58, 110, 165)
    Private ReadOnly BlueDark As Color = Color.FromArgb(26, 49, 80)
    Private ReadOnly Gold As Color = Color.FromArgb(255, 215, 0)

    Private pnlBg As Panel
    Private txtUsuario As RadTextBox
    Private txtPassword As RadTextBox
    Private lblError As Label
    Private btnEntrar As RadButton

    Public Sub New()
        InicializarUi()
    End Sub

    Private Sub InicializarUi()
        Text = "Acceso — Gouda Web"
        StartPosition = FormStartPosition.CenterScreen
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False
        MinimizeBox = True
        ClientSize = New Size(344, 248)

        pnlBg = New Panel With {.Dock = DockStyle.Fill}
        AddHandler pnlBg.Paint, AddressOf Fondo_Paint
        Controls.Add(pnlBg)

        Dim m = 24
        Dim w = ClientSize.Width - m * 2

        pnlBg.Controls.Add(Etiqueta("Usuario:", New Point(m, 78)))
        txtUsuario = CajaTexto(New Rectangle(m, 96, w, 26))
        pnlBg.Controls.Add(txtUsuario)

        pnlBg.Controls.Add(Etiqueta("Contraseña:", New Point(m, 128)))
        txtPassword = CajaTexto(New Rectangle(m, 146, w, 26))
        txtPassword.PasswordChar = "●"c
        pnlBg.Controls.Add(txtPassword)

        lblError = New Label With {
            .Bounds = New Rectangle(m, 176, w, 16),
            .ForeColor = Color.FromArgb(255, 205, 205),
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .TextAlign = ContentAlignment.MiddleLeft, .BackColor = Color.Transparent, .Visible = False}
        pnlBg.Controls.Add(lblError)

        btnEntrar = New RadButton With {
            .Text = "Entrar",
            .Bounds = New Rectangle(ClientSize.Width - m - 116, 200, 116, 32)}
        AddHandler btnEntrar.Click, AddressOf OnLogin
        pnlBg.Controls.Add(btnEntrar)

        pnlBg.Controls.Add(New Label With {
            .Text = "GW_2026.06.26.1", .Bounds = New Rectangle(14, 208, 160, 16),
            .ForeColor = Color.FromArgb(150, 190, 225), .Font = New Font("Segoe UI", 7.5F),
            .BackColor = Color.Transparent})

        AddHandler txtUsuario.KeyDown, AddressOf Enter_KeyDown
        AddHandler txtPassword.KeyDown, AddressOf Enter_KeyDown
        ActiveControl = txtUsuario
    End Sub

    Private Sub Fondo_Paint(sender As Object, e As PaintEventArgs)
        Dim g = e.Graphics
        Using br As New LinearGradientBrush(pnlBg.ClientRectangle, BlueLight, BlueDark, 55.0F)
            g.FillRectangle(br, pnlBg.ClientRectangle)
        End Using
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using p As New Pen(Color.FromArgb(28, 255, 255, 255), 1.4F)
            For Each r In {54, 92, 140, 190}
                g.DrawEllipse(p, -40 - r \ 2, -50 - r \ 2, r * 2, r * 2)
            Next
        End Using
        g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAlias
        Using f As New Font("Segoe UI", 20.0F, FontStyle.Bold)
            Dim t1 = "Gouda", t2 = "Web"
            Dim w1 = TextRenderer.MeasureText(g, t1, f, Size.Empty, TextFormatFlags.NoPadding).Width
            TextRenderer.DrawText(g, t1, f, New Point(24, 16), Color.White, TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, t2, f, New Point(24 + w1 + 2, 16), Gold, TextFormatFlags.NoPadding)
        End Using
        Using f As New Font("Segoe UI", 7.5F)
            TextRenderer.DrawText(g, "Controla el potencial de tu negocio", f,
                New Point(26, 52), Color.FromArgb(200, 220, 240), TextFormatFlags.NoPadding)
        End Using
    End Sub

    Private Function Etiqueta(texto As String, pos As Point) As Label
        Return New Label With {.Text = texto, .Location = pos, .AutoSize = True, .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .BackColor = Color.Transparent}
    End Function

    Private Function CajaTexto(b As Rectangle) As RadTextBox
        Return New RadTextBox With {.Bounds = b, .Font = New Font("Segoe UI", 10.0F)}
    End Function

    Private Sub Enter_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.Handled = True : e.SuppressKeyPress = True
            OnLogin(Nothing, Nothing)
        End If
    End Sub

    Private Async Sub OnLogin(sender As Object, e As EventArgs)
        MostrarError("")
        Dim usuario = txtUsuario.Text.Trim()
        Dim clave = txtPassword.Text
        If usuario = "" OrElse clave = "" Then
            MostrarError("Ingrese usuario y contraseña.") : Return
        End If

        btnEntrar.Enabled = False
        btnEntrar.Text = "Entrando..."
        Cursor = Cursors.WaitCursor
        Try
            Dim u = Await Task.Run(Function() Db.Authenticate(usuario, clave))
            If u Is Nothing Then
                MostrarError("Credenciales incorrectas.") : Return
            End If
            AppState.Usuario = u
            DialogResult = DialogResult.OK
            Close()
        Catch ex As Exception
            MostrarError("Sin conexión con el servidor.")
        Finally
            Cursor = Cursors.Default
            btnEntrar.Enabled = True
            btnEntrar.Text = "Entrar"
        End Try
    End Sub

    Private Sub MostrarError(msg As String)
        lblError.Visible = Not String.IsNullOrEmpty(msg)
        lblError.Text = msg
    End Sub

End Class
