Imports Telerik.WinControls.UI

''' <summary>
''' Pantalla Administración → Apariencia (recurso 33). Réplica del marco
''' funcional de AparienciaView.vue (toolbar Guardar/Descartar + permiso de
''' actualización), SIN los controles de paddings/espaciados. El primer
''' control y primera variable a guardar es el TEMA (RadDropDownList).
''' </summary>
Public Class ucApariencia
    Inherits ucModulo

    Private Const RECURSO As Integer = 33
    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly Green As Color = Color.FromArgb(46, 125, 50)

    Private _perm As New RecursoPermiso()
    Private _temaGuardado As String
    Private _mayusGuardado As Boolean

    Private cboTema As RadDropDownList
    Private chkMayus As RadCheckBox
    Private btnGuardar, btnDescartar As RadButton
    Private lblStatus As Label
    Private ReadOnly _tip As New ToolTip()

    Public Sub New()
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(16)
        _temaGuardado = Config.Datos.Tema
        _mayusGuardado = Config.Datos.Mayusculas
        CargarPermisos()
        ConstruirUi()
        ActualizarUi()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        If disposing Then
            ' Al salir sin guardar, revierte el preview al tema persistido.
            Try
                If Not String.Equals(Temas.Actual(), _temaGuardado, StringComparison.OrdinalIgnoreCase) Then
                    Temas.Aplicar(_temaGuardado)
                End If
                ' Revierte la preferencia de mayúsculas si no se guardó.
                Config.Datos.Mayusculas = _mayusGuardado
            Catch
            End Try
        End If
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
                e.Graphics.FillRectangle(Brushes.White, 0, 0, 150, tabs.Height - 2)
                e.Graphics.FillRectangle(New SolidBrush(Navy), 0, 0, 150, 2)
                TextRenderer.DrawText(e.Graphics, "Apariencia", New Font("Segoe UI", 9.5F, FontStyle.Bold),
                    New Rectangle(14, 0, 140, tabs.Height), Navy, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)
            End Sub

        Dim toolbar = ConstruirToolbar()

        card.Controls.Add(body)
        card.Controls.Add(tabs)
        card.Controls.Add(toolbar)
        card.Controls.Add(lblStatus)
        Controls.Add(card)
    End Sub

    Private Function ConstruirToolbar() As Panel
        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 46,
            .BackColor = Color.FromArgb(244, 246, 248), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)

        Dim flow As New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = False, .BackColor = Color.Transparent}

        btnGuardar = New RadButton With {.Text = "Guardar", .ForeColor = Green, .AutoSize = True, .Margin = New Padding(2, 0, 2, 0)}
        AddHandler btnGuardar.Click, AddressOf OnGuardar
        btnDescartar = New RadButton With {.Text = "Descartar", .AutoSize = True, .Margin = New Padding(2, 0, 2, 0)}
        AddHandler btnDescartar.Click, AddressOf OnDescartar

        Dim btnCerrar As New RadButton With {.Text = "Cerrar", .ForeColor = Color.FromArgb(198, 40, 40),
            .AutoSize = True, .Margin = New Padding(2, 0, 2, 0)}
        AddHandler btnCerrar.Click, Sub() SolicitarCierre()

        flow.Controls.Add(btnGuardar)
        flow.Controls.Add(btnDescartar)
        flow.Controls.Add(btnCerrar)

        Dim lblHint As New Label With {.Dock = DockStyle.Right, .Width = 360, .ForeColor = Color.Gray,
            .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleRight,
            .Text = "Los cambios se ven en vivo. Guardar fija el tema por defecto.   "}

        bar.Controls.Add(flow)
        bar.Controls.Add(lblHint)
        Return bar
    End Function

    Private Sub ConstruirBody(body As Panel)
        Dim lblSec As New Label With {.Text = "PREFERENCIAS GENERALES", .Location = New Point(4, 4), .AutoSize = True,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Navy}
        Dim linea As New Panel With {.Location = New Point(4, 28), .Size = New Size(420, 2), .BackColor = Color.FromArgb(227, 233, 242)}

        Dim lblTema As New Label With {.Text = "TEMA", .Location = New Point(4, 44), .Size = New Size(120, 16),
            .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)}
        cboTema = New RadDropDownList With {.DropDownStyle = Telerik.WinControls.RadDropDownStyle.DropDownList,
            .Location = New Point(4, 64), .Width = 220}
        For Each t In Temas.Disponibles
            cboTema.Items.Add(New RadListDataItem(t))
        Next
        Dim idx = Temas.Disponibles.IndexOf(Temas.Actual())
        cboTema.SelectedIndex = If(idx >= 0, idx, 0)
        AddHandler cboTema.SelectedIndexChanged, Sub(s, ev)
                                                     If cboTema.SelectedItem IsNot Nothing Then Temas.Aplicar(cboTema.Text)
                                                 End Sub

        Dim lblDesc As New Label With {.Text = "Selecciona el tema visual de la aplicación. Se aplica en vivo; pulsa Guardar para fijarlo como predeterminado.",
            .Location = New Point(4, 98), .Size = New Size(440, 34), .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.5F)}

        Dim lblTexto As New Label With {.Text = "CAPTURA DE TEXTO", .Location = New Point(4, 144), .Size = New Size(200, 16),
            .Font = New Font("Segoe UI", 7.75F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)}
        chkMayus = New RadCheckBox With {.Text = "Escribir los campos de texto en MAYÚSCULAS", .Location = New Point(4, 164), .AutoSize = True}
        chkMayus.Checked = Config.Datos.Mayusculas
        AddHandler chkMayus.CheckStateChanged, Sub() Config.Datos.Mayusculas = (chkMayus.Checked)
        Dim lblMayusDesc As New Label With {
            .Text = "Si está activado, todo lo que se teclee en los campos alfanuméricos se convierte a mayúsculas (no aplica a contraseñas). Si se desactiva, se permite cualquier combinación.",
            .Location = New Point(4, 190), .Size = New Size(560, 40), .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.5F)}

        body.Controls.Add(lblSec)
        body.Controls.Add(linea)
        body.Controls.Add(lblTema)
        body.Controls.Add(cboTema)
        body.Controls.Add(lblDesc)
        body.Controls.Add(lblTexto)
        body.Controls.Add(chkMayus)
        body.Controls.Add(lblMayusDesc)
    End Sub

    ' ── Acciones ─────────────────────────────────────────────────────
    Private Sub OnGuardar(sender As Object, e As EventArgs)
        If Not _perm.Write Then
            MessageBox.Show("Sin permiso de actualización (recurso 33).", "Apariencia",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        Dim tema = cboTema.Text
        Config.Datos.Tema = tema
        Config.Datos.Mayusculas = chkMayus.Checked
        Config.Guardar()
        _temaGuardado = tema
        _mayusGuardado = chkMayus.Checked
        Estado($"Apariencia guardada. Tema: {tema} · Mayúsculas: {If(chkMayus.Checked, "Sí", "No")}.")
    End Sub

    Private Sub OnDescartar(sender As Object, e As EventArgs)
        Temas.Aplicar(_temaGuardado)
        Dim idx = Temas.Disponibles.IndexOf(_temaGuardado)
        If idx >= 0 Then cboTema.SelectedIndex = idx
        Config.Datos.Mayusculas = _mayusGuardado
        chkMayus.Checked = _mayusGuardado
        Estado("Cambios descartados.")
    End Sub

    Private Sub ActualizarUi()
        btnGuardar.Enabled = _perm.Write
        _tip.SetToolTip(btnGuardar, If(_perm.Write, "Guardar", "Sin permiso de actualización (recurso 33)"))
        Estado($"Tema actual: {Temas.Actual()}.")
    End Sub

    Private Sub Estado(msg As String)
        lblStatus.Text = msg
    End Sub

End Class
