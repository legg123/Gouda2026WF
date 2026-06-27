Imports Telerik.WinControls.UI

''' <summary>
''' Búsqueda de productos con consulta SERVER-SIDE (réplica del lookup de
''' ProductosView.vue): re-consulta sp_Productos por familia + texto con
''' límite (50), en vez de traer todos los registros. Más rápido en remoto.
''' </summary>
Public Class frmLookupProductos
    Inherits RadForm

    Private Const LIMITE As Integer = 50
    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly _idFamilia As Integer
    Private ReadOnly _idActual As Integer

    Private grid As RadGridView
    Private txt As RadTextBox
    Private lblInfo As Label
    Private WithEvents _debounce As New Timer() With {.Interval = 350}

    Public Property Seleccion As Producto

    Public Sub New(idFamilia As Integer, tituloFamilia As String, Optional idActual As Integer = 0)
        _idFamilia = idFamilia
        _idActual = idActual
        InicializarUi(tituloFamilia)
        Consultar()
    End Sub

    Private Sub InicializarUi(tituloFamilia As String)
        Text = If(_idFamilia > 0, $"Seleccionar producto — Familia: {tituloFamilia}", "Seleccionar producto (todas las familias)")
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False : MinimizeBox = False
        ClientSize = New Size(680, 480)

        Dim barra As New Panel With {.Dock = DockStyle.Top, .Height = 50, .BackColor = Color.White, .Padding = New Padding(14, 10, 14, 6)}
        txt = New RadTextBox With {.Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 11.0F), .NullText = "Escriba para buscar por código o nombre..."}
        AddHandler txt.TextChanged, Sub()
                                        _debounce.Stop()
                                        _debounce.Start()
                                    End Sub
        AddHandler txt.KeyDown, Sub(s, e)
                                    If e.KeyCode = Keys.Enter Then e.Handled = True : Aceptar()
                                    If e.KeyCode = Keys.Down Then grid.Focus()
                                End Sub
        barra.Controls.Add(txt)

        Dim pie As New Panel With {.Dock = DockStyle.Bottom, .Height = 52, .BackColor = Color.FromArgb(245, 247, 250), .Padding = New Padding(14, 10, 14, 10)}
        lblInfo = New Label With {.Dock = DockStyle.Left, .Width = 320, .ForeColor = Color.Gray, .Font = New Font("Segoe UI", 8.5F), .TextAlign = ContentAlignment.MiddleLeft}
        Dim btnSel As New RadButton With {.Text = "Seleccionar", .Dock = DockStyle.Right, .Width = 120}
        AddHandler btnSel.Click, Sub() Aceptar()
        Dim btnCancel As New RadButton With {.Text = "Cancelar", .Dock = DockStyle.Right, .Width = 100}
        AddHandler btnCancel.Click, Sub() DialogResult = DialogResult.Cancel
        Dim sep As New Panel With {.Dock = DockStyle.Right, .Width = 8}
        pie.Controls.Add(lblInfo) : pie.Controls.Add(btnSel) : pie.Controls.Add(sep) : pie.Controls.Add(btnCancel)

        grid = New RadGridView With {.Dock = DockStyle.Fill, .ReadOnly = True, .MultiSelect = False, .AutoGenerateColumns = False}
        grid.ShowGroupPanel = False
        grid.MasterTemplate.AllowAddNewRow = False
        grid.MasterTemplate.ShowRowHeaderColumn = False
        grid.SelectionMode = GridViewSelectionMode.FullRowSelect
        grid.Columns.Add(New GridViewTextBoxColumn("C_Producto") With {.HeaderText = "Código", .FieldName = "C_Producto", .Width = 130, .MaxWidth = 130, .MinWidth = 80})
        grid.Columns.Add(New GridViewTextBoxColumn("N_Producto") With {.HeaderText = "Nombre", .FieldName = "N_Producto"})
        grid.Columns.Add(New GridViewTextBoxColumn("N_Familia") With {.HeaderText = "Familia", .FieldName = "N_Familia", .Width = 150, .MaxWidth = 150, .MinWidth = 80})
        grid.AutoSizeColumnsMode = GridViewAutoSizeColumnsMode.Fill
        AddHandler grid.CellDoubleClick, Sub(s, e) Aceptar()
        AddHandler grid.KeyDown, Sub(s, e)
                                     If e.KeyCode = Keys.Enter Then e.Handled = True : Aceptar()
                                 End Sub

        Controls.Add(grid)
        Controls.Add(barra)
        Controls.Add(pie)
        ActiveControl = txt
    End Sub

    Private Sub _debounce_Tick(sender As Object, e As EventArgs) Handles _debounce.Tick
        _debounce.Stop()
        Consultar()
    End Sub

    Private Sub Consultar()
        Try
            Cursor = Cursors.WaitCursor
            Dim datos = Catalogos.ListarProductos(_idFamilia, txt.Text.Trim(), LIMITE)
            grid.DataSource = datos
            lblInfo.Text = $"{datos.Count} resultado(s) (máx {LIMITE})."
            If grid.Rows.Count > 0 Then
                Dim sel As GridViewRowInfo = Nothing
                If _idActual > 0 Then
                    For Each row As GridViewRowInfo In grid.Rows
                        Dim p = TryCast(row.DataBoundItem, Producto)
                        If p IsNot Nothing AndAlso p.Id_Producto = _idActual Then sel = row : Exit For
                    Next
                End If
                If sel Is Nothing Then sel = grid.Rows(0)
                sel.IsSelected = True : grid.CurrentRow = sel
            End If
        Catch ex As Exception
            lblInfo.Text = "Error: " & ex.Message
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub Aceptar()
        If grid.CurrentRow Is Nothing Then Return
        Seleccion = TryCast(grid.CurrentRow.DataBoundItem, Producto)
        If Seleccion IsNot Nothing Then DialogResult = DialogResult.OK
    End Sub

End Class
