Imports System.Linq
Imports System.Reflection
Imports Telerik.WinControls.UI

''' <summary>
''' Diálogo de búsqueda genérico con RadGridView. Reglas generales:
'''  • Al abrir, preselecciona el registro cuyo id coincide con el valor actual.
'''  • El texto de búsqueda filtra sobre TODAS las columnas (filtro general).
''' </summary>
Public Class frmLookup
    Inherits RadForm

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly _todos As List(Of Object)
    Private ReadOnly _campos As String()
    Private ReadOnly _props As New List(Of PropertyInfo)
    Private ReadOnly _keyProp As String
    Private ReadOnly _valorActual As Object
    Private grid As RadGridView
    Private txt As RadTextBox

    Public Property Seleccion As Object

    Public Sub New(titulo As String, datos As System.Collections.IEnumerable,
                   columnas As (campo As String, titulo As String, ancho As Integer)(),
                   Optional keyProp As String = Nothing, Optional valorActual As Object = Nothing)
        _todos = datos.Cast(Of Object)().ToList()
        _campos = columnas.Select(Function(c) c.campo).ToArray()
        _keyProp = keyProp
        _valorActual = valorActual
        If _todos.Count > 0 Then
            Dim t = _todos(0).GetType()
            For Each campo In _campos
                _props.Add(t.GetProperty(campo))
            Next
        End If
        InicializarUi(titulo, columnas)
        Filtrar("")
    End Sub

    Private Sub InicializarUi(titulo As String, columnas As (campo As String, titulo As String, ancho As Integer)())
        Text = titulo
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False : MinimizeBox = False
        ClientSize = New Size(640, 470)

        Dim barra As New Panel With {.Dock = DockStyle.Top, .Height = 50, .BackColor = Color.White, .Padding = New Padding(14, 10, 14, 6)}
        txt = New RadTextBox With {.Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 11.0F), .NullText = "Buscar en todos los campos..."}
        AddHandler txt.TextChanged, Sub() Filtrar(txt.Text)
        AddHandler txt.KeyDown, Sub(s, e)
                                    If e.KeyCode = Keys.Enter Then e.Handled = True : Aceptar()
                                    If e.KeyCode = Keys.Down Then grid.Focus()
                                End Sub
        barra.Controls.Add(txt)

        Dim pie As New Panel With {.Dock = DockStyle.Bottom, .Height = 52, .BackColor = Color.FromArgb(245, 247, 250), .Padding = New Padding(14, 10, 14, 10)}
        Dim btnSel As New RadButton With {.Text = "Seleccionar", .Dock = DockStyle.Right, .Width = 120}
        AddHandler btnSel.Click, Sub() Aceptar()
        Dim btnCancel As New RadButton With {.Text = "Cancelar", .Dock = DockStyle.Right, .Width = 100}
        AddHandler btnCancel.Click, Sub() DialogResult = DialogResult.Cancel
        Dim sep As New Panel With {.Dock = DockStyle.Right, .Width = 8}
        pie.Controls.Add(btnSel) : pie.Controls.Add(sep) : pie.Controls.Add(btnCancel)

        grid = New RadGridView()
        GridBase.Configurar(grid)
        For Each col In columnas
            grid.Columns.Add(GridBase.ColTxt(col.campo, col.titulo, col.ancho, fijo:=True))
        Next
        AddHandler grid.CellDoubleClick, Sub(s, e) Aceptar()
        AddHandler grid.KeyDown, Sub(s, e)
                                     If e.KeyCode = Keys.Enter Then e.Handled = True : Aceptar()
                                 End Sub

        Controls.Add(grid)
        Controls.Add(barra)
        Controls.Add(pie)
        ActiveControl = txt
        AddHandler Shown, AddressOf Frm_Shown
    End Sub

    ' La preselección se hace al mostrar (cuando el grid ya está enlazado).
    Private Sub Frm_Shown(sender As Object, e As EventArgs)
        If grid.Rows.Count = 0 Then Return
        If _valorActual IsNot Nothing AndAlso SeleccionarActual() Then Return
        grid.Rows(0).IsSelected = True
        grid.CurrentRow = grid.Rows(0)
    End Sub

    ' Filtro general: coincide si ALGUNA columna contiene el texto.
    Private Sub Filtrar(texto As String)
        Dim t = If(texto, "").Trim().ToUpperInvariant()
        Dim datos As List(Of Object)
        If t = "" Then
            datos = _todos
        Else
            datos = _todos.Where(Function(o) CoincideEnAlgunCampo(o, t)).ToList()
        End If
        grid.DataSource = datos
        If grid.Rows.Count > 0 Then
            grid.Rows(0).IsSelected = True
            grid.CurrentRow = grid.Rows(0)
        End If
    End Sub

    Private Function CoincideEnAlgunCampo(o As Object, t As String) As Boolean
        For Each p In _props
            If p Is Nothing Then Continue For
            Dim v = p.GetValue(o)
            If v IsNot Nothing AndAlso Convert.ToString(v).ToUpperInvariant().Contains(t) Then Return True
        Next
        Return False
    End Function

    Private Function SeleccionarActual() As Boolean
        Dim objetivo = Convert.ToString(_valorActual).Trim()
        For Each row As GridViewRowInfo In grid.Rows
            Dim o = row.DataBoundItem
            If o Is Nothing Then Continue For
            Dim pk = o.GetType().GetProperty(_keyProp)
            If pk Is Nothing Then Exit For
            If String.Equals(Convert.ToString(pk.GetValue(o)).Trim(), objetivo, StringComparison.OrdinalIgnoreCase) Then
                row.IsSelected = True
                grid.CurrentRow = row
                grid.TableElement.ScrollToRow(row)
                Return True
            End If
        Next
        Return False
    End Function

    Private Sub Aceptar()
        If grid.CurrentRow Is Nothing Then Return
        Seleccion = grid.CurrentRow.DataBoundItem
        If Seleccion IsNot Nothing Then DialogResult = DialogResult.OK
    End Sub

End Class
