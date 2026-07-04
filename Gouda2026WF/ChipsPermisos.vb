''' <summary>
''' Indicadores de permisos R/W/D/I para la toolbar de un módulo. Se ancla
''' a la derecha (DockStyle.Right) y centra los chips verticalmente a la
''' altura de los botones de la barra.
''' </summary>
Public Class ChipsPermisos
    Inherits Panel

    Private Const TAM As Integer = 22
    Private Const PASO As Integer = 28
    Private ReadOnly _chips As Label()
    Private ReadOnly _tip As New ToolTip()

    Public Sub New()
        Dock = DockStyle.Right
        BackColor = Color.Transparent
        Width = 8 + PASO * 4

        _chips = {Chip("R", "READ"), Chip("W", "WRITE"), Chip("D", "DELETE"), Chip("I", "INSERT")}
        For i = 0 To _chips.Length - 1
            _chips(i).Left = 4 + i * PASO
            Controls.Add(_chips(i))
        Next
        AddHandler Resize, Sub() Centrar()
        Centrar()
    End Sub

    Private Sub Centrar()
        Dim y = Math.Max(0, (Height - TAM) \ 2)
        For Each c In _chips
            c.Top = y
        Next
    End Sub

    Private Function Chip(letra As String, tip As String) As Label
        Dim l As New Label With {.Text = letra, .Size = New Size(24, TAM),
            .TextAlign = ContentAlignment.MiddleCenter, .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .BorderStyle = BorderStyle.FixedSingle}
        _tip.SetToolTip(l, tip)
        Return l
    End Function

    ''' <summary>Actualiza el estado visual de los 4 chips según los permisos.</summary>
    Public Sub Actualizar(perm As RecursoPermiso)
        Estado(_chips(0), perm.Read)
        Estado(_chips(1), perm.Write)
        Estado(_chips(2), perm.Delete)
        Estado(_chips(3), perm.Insert)
    End Sub

    Private Sub Estado(chip As Label, activo As Boolean)
        If activo Then
            chip.BackColor = Color.FromArgb(232, 245, 233)
            chip.ForeColor = Color.FromArgb(46, 125, 50)
            chip.Font = New Font("Segoe UI", 8.0F, FontStyle.Bold)
        Else
            chip.BackColor = Color.FromArgb(245, 245, 245)
            chip.ForeColor = Color.Silver
            chip.Font = New Font("Segoe UI", 8.0F, FontStyle.Bold Or FontStyle.Strikeout)
        End If
    End Sub

End Class
