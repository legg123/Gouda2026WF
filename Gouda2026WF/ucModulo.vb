Imports Telerik.WinControls.UI

''' <summary>
''' Base de los módulos del sistema. Permite que frmPrincipal los mantenga
''' abiertos (en caché) al cambiar de pantalla y los cierre/libere bajo
''' demanda mediante el botón "Cerrar" (evento CerrarSolicitado).
''' Incluye un armazón estándar (card + toolbar + pestaña + status).
''' </summary>
Public Class ucModulo
    Inherits UserControl

    Public Property Ruta As String
    Public Property Titulo As String
    Public Event CerrarSolicitado(modulo As ucModulo)

    Protected ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Protected ReadOnly RojoC As Color = Color.FromArgb(198, 40, 40)
    Protected ReadOnly VerdeC As Color = Color.FromArgb(46, 125, 50)
    Protected ReadOnly NaranjaC As Color = Color.FromArgb(230, 81, 0)
    Protected ReadOnly GrisC As Color = Color.FromArgb(90, 90, 90)

    Protected _flowToolbar As FlowLayoutPanel
    Protected _body As Panel
    Protected _status As Label

    Protected Sub SolicitarCierre()
        RaiseEvent CerrarSolicitado(Me)
    End Sub

    ''' <summary>Construye el armazón estándar (card blanca + toolbar + pestaña + status).</summary>
    Protected Sub ConstruirShell(tituloTab As String)
        BackColor = Color.FromArgb(245, 247, 250)
        Padding = New Padding(16)

        Dim card As New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White}
        AddHandler card.Paint, Sub(s, e) e.Graphics.DrawRectangle(Pens.Gainsboro, 0, 0, card.Width - 1, card.Height - 1)

        _status = New Label With {.Dock = DockStyle.Bottom, .Height = 24, .BackColor = Color.FromArgb(248, 249, 250),
            .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.0F), .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(12, 0, 0, 0)}

        _body = New Panel With {.Dock = DockStyle.Fill, .BackColor = Color.White, .Padding = New Padding(20)}

        Dim tabs As New Panel With {.Dock = DockStyle.Top, .Height = 34, .BackColor = Color.FromArgb(240, 242, 245)}
        AddHandler tabs.Paint,
            Sub(s, e)
                Dim w = Math.Min(220, TextRenderer.MeasureText(tituloTab, New Font("Segoe UI", 9.5F, FontStyle.Bold)).Width + 28)
                e.Graphics.FillRectangle(New SolidBrush(Navy), 0, tabs.Height - 2, tabs.Width, 2)
                e.Graphics.FillRectangle(Brushes.White, 0, 0, w, tabs.Height - 2)
                e.Graphics.FillRectangle(New SolidBrush(Navy), 0, 0, w, 2)
                TextRenderer.DrawText(e.Graphics, tituloTab, New Font("Segoe UI", 9.5F, FontStyle.Bold),
                    New Rectangle(14, 0, w, tabs.Height), Navy, TextFormatFlags.VerticalCenter Or TextFormatFlags.Left)
            End Sub

        Dim bar As New Panel With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Color.FromArgb(244, 246, 248), .Padding = New Padding(10, 7, 10, 7)}
        AddHandler bar.Paint, Sub(s, e) e.Graphics.DrawLine(Pens.Gainsboro, 0, bar.Height - 1, bar.Width, bar.Height - 1)
        _flowToolbar = New FlowLayoutPanel With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = False, .BackColor = Color.Transparent}
        bar.Controls.Add(_flowToolbar)

        card.Controls.Add(_body)
        card.Controls.Add(tabs)
        card.Controls.Add(bar)
        card.Controls.Add(_status)
        Controls.Add(card)
    End Sub

    Protected Function BotonTool(texto As String, color As Color, handler As EventHandler) As RadButton
        Dim b As New RadButton With {.Text = texto, .ForeColor = color, .AutoSize = True,
            .Font = New Font("Segoe UI", 8.75F), .Margin = New Padding(2, 0, 2, 0)}
        AddHandler b.Click, handler
        Return b
    End Function

    Protected Function SepTool() As Panel
        Return New Panel With {.Width = 9, .Height = 28, .Margin = New Padding(4, 1, 4, 1), .BackColor = Color.Transparent}
    End Function

    ''' <summary>Agrega el botón "Cerrar" al final de la toolbar.</summary>
    Protected Sub AgregarCerrar()
        _flowToolbar.Controls.Add(SepTool())
        _flowToolbar.Controls.Add(BotonTool("Cerrar", RojoC, Sub() SolicitarCierre()))
    End Sub

    Protected Sub Estado(msg As String)
        If _status IsNot Nothing Then _status.Text = msg
    End Sub

End Class
