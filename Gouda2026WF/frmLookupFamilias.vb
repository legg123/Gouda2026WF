Imports Telerik.WinControls.UI

''' <summary>
''' Diálogo de búsqueda de Familias con RadGridView (Telerik).
''' Filtro en vivo; doble clic / Enter / Seleccionar devuelve la fila.
''' </summary>
Public Class frmLookupFamilias
    Inherits RadForm

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)

    Private ReadOnly _todas As List(Of Familia)
    Private txtBuscar As RadTextBox
    Private grid As RadGridView
    Private lblCount As Label

    Public Property Seleccion As Familia

    Public Sub New(familias As List(Of Familia), Optional idActual As Integer = 0)
        _todas = familias
        InicializarUi()
        Filtrar("")
        SeleccionarId(idActual)
    End Sub

    Private Sub InicializarUi()
        Text = "Seleccionar Familia"
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False : MinimizeBox = False
        ClientSize = New Size(560, 470)

        Dim barra As New Panel With {.Dock = DockStyle.Top, .Height = 50, .BackColor = Color.White, .Padding = New Padding(14, 10, 14, 6)}
        txtBuscar = New RadTextBox With {.Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 11.0F), .NullText = "Buscar familia..."}
        AddHandler txtBuscar.TextChanged, Sub() Filtrar(txtBuscar.Text)
        AddHandler txtBuscar.KeyDown, AddressOf Buscar_KeyDown
        barra.Controls.Add(txtBuscar)

        Dim pie As New Panel With {.Dock = DockStyle.Bottom, .Height = 52, .BackColor = Color.FromArgb(245, 247, 250), .Padding = New Padding(14, 10, 14, 10)}
        lblCount = New Label With {.Dock = DockStyle.Left, .Width = 160, .ForeColor = Color.Gray,
            .Font = New Font("Segoe UI", 8.5F), .TextAlign = ContentAlignment.MiddleLeft}
        Dim btnSel As New RadButton With {.Text = "Seleccionar", .Dock = DockStyle.Right, .Width = 120}
        AddHandler btnSel.Click, Sub() Aceptar()
        Dim btnCancel As New RadButton With {.Text = "Cancelar", .Dock = DockStyle.Right, .Width = 100}
        AddHandler btnCancel.Click, Sub() DialogResult = DialogResult.Cancel
        Dim sep As New Panel With {.Dock = DockStyle.Right, .Width = 8}
        pie.Controls.Add(lblCount)
        pie.Controls.Add(btnSel)
        pie.Controls.Add(sep)
        pie.Controls.Add(btnCancel)

        grid = New RadGridView()
        GridBase.Configurar(grid)
        grid.MasterTemplate.AllowColumnReorder = False

        Dim colId As New GridViewTextBoxColumn("Id_Familia") With {.HeaderText = "#", .FieldName = "Id_Familia",
            .TextAlignment = ContentAlignment.MiddleCenter, .Width = 70, .MinWidth = 50, .MaxWidth = 80}
        grid.Columns.Add(colId)
        grid.Columns.Add(GridBase.ColTxt("N_Familia", "Nombre de Familia"))

        AddHandler grid.CellDoubleClick, Sub(s, e) Aceptar()
        AddHandler grid.KeyDown, Sub(s, e)
                                     If e.KeyCode = Keys.Enter Then e.Handled = True : Aceptar()
                                 End Sub

        Controls.Add(grid)
        Controls.Add(barra)
        Controls.Add(pie)

        ActiveControl = txtBuscar
    End Sub

    Private Sub Filtrar(texto As String)
        Dim t = If(texto, "").Trim().ToUpperInvariant()
        Dim datos = If(t = "", _todas, _todas.Where(Function(f) f.N_Familia.ToUpperInvariant().Contains(t)).ToList())
        grid.DataSource = datos
        lblCount.Text = $"{datos.Count} de {_todas.Count} familias"
        If grid.Rows.Count > 0 Then
            grid.Rows(0).IsSelected = True
            grid.TableElement.ScrollToRow(grid.Rows(0))
        End If
    End Sub

    Private Sub SeleccionarId(id As Integer)
        If id <= 0 Then Return
        For Each row As GridViewRowInfo In grid.Rows
            Dim f = TryCast(row.DataBoundItem, Familia)
            If f IsNot Nothing AndAlso f.Id_Familia = id Then
                row.IsSelected = True
                grid.TableElement.ScrollToRow(row)
                Exit For
            End If
        Next
    End Sub

    Private Sub Buscar_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Down AndAlso grid.Rows.Count > 0 Then
            grid.Focus() : e.Handled = True
        ElseIf e.KeyCode = Keys.Enter Then
            e.Handled = True : Aceptar()
        End If
    End Sub

    Private Sub Aceptar()
        If grid.CurrentRow Is Nothing Then Return
        Seleccion = TryCast(grid.CurrentRow.DataBoundItem, Familia)
        If Seleccion IsNot Nothing Then DialogResult = DialogResult.OK
    End Sub

End Class
