Imports System.Windows.Forms
Imports Telerik.WinControls
Imports Telerik.WinControls.UI

''' <summary>
''' Helper central de grids (equivalente al componente KendoGrid.vue del origen).
''' Unifica la configuración repetida de RadGridView y aporta builders de columna
''' y el tooltip de celda truncada (muestra el valor completo al pasar el mouse
''' cuando el texto no cabe en la celda).
''' </summary>
Public Module GridBase

    ''' <summary>Aplica el estándar de configuración del proyecto a un RadGridView.</summary>
    ''' <param name="editable">False ⇒ ReadOnly. True ⇒ permite edición (p. ej. checkbox).</param>
    ''' <param name="filtro">Habilita la fila de filtros de Telerik.</param>
    ''' <param name="dock">Si True, Dock = Fill.</param>
    ''' <param name="tooltips">Si True, engancha el tooltip de celda truncada.</param>
    Public Sub Configurar(g As RadGridView,
                          Optional editable As Boolean = False,
                          Optional filtro As Boolean = False,
                          Optional dock As Boolean = True,
                          Optional tooltips As Boolean = True)
        g.AutoGenerateColumns = False
        g.MultiSelect = False
        g.ReadOnly = Not editable
        g.ShowGroupPanel = False
        g.EnableFiltering = filtro
        g.MasterTemplate.AllowAddNewRow = False
        g.MasterTemplate.ShowRowHeaderColumn = False
        g.SelectionMode = GridViewSelectionMode.FullRowSelect
        g.AutoSizeColumnsMode = GridViewAutoSizeColumnsMode.Fill
        If dock Then g.Dock = DockStyle.Fill
        If tooltips Then
            RemoveHandler g.ToolTipTextNeeded, AddressOf OnCellToolTip
            AddHandler g.ToolTipTextNeeded, AddressOf OnCellToolTip
        End If
    End Sub

    ''' <summary>Columna de texto. width=0 ⇒ se reparte con Fill; width&gt;0 ⇒ ancho;
    ''' fijo=True ⇒ además bloquea el ancho con MaxWidth.</summary>
    Public Function ColTxt(field As String, header As String,
                           Optional width As Integer = 0,
                           Optional ro As Boolean = True,
                           Optional fijo As Boolean = False) As GridViewTextBoxColumn
        Dim c As New GridViewTextBoxColumn(field) With {.HeaderText = header, .FieldName = field, .ReadOnly = ro}
        If width > 0 Then
            c.Width = width
            c.MinWidth = Math.Min(width, 60)
            If fijo Then c.MaxWidth = width
        End If
        Return c
    End Function

    ''' <summary>Columna decimal alineada a la derecha con N decimales.</summary>
    Public Function ColDec(field As String, header As String,
                           Optional width As Integer = 110,
                           Optional decimales As Integer = 2,
                           Optional ro As Boolean = True) As GridViewDecimalColumn
        Dim c As New GridViewDecimalColumn(field) With {
            .HeaderText = header, .FieldName = field, .ReadOnly = ro,
            .FormatString = "{0:N" & decimales & "}", .TextAlignment = ContentAlignment.MiddleRight}
        If width > 0 Then c.Width = width : c.MinWidth = Math.Min(width, 60)
        Return c
    End Function

    ''' <summary>Columna de fecha con formato dd/MM/yyyy (o con hora si hora=True).</summary>
    Public Function ColFecha(field As String, header As String,
                             Optional width As Integer = 110,
                             Optional hora As Boolean = False,
                             Optional ro As Boolean = True) As GridViewDateTimeColumn
        Dim c As New GridViewDateTimeColumn(field) With {
            .HeaderText = header, .FieldName = field, .ReadOnly = ro,
            .FormatString = If(hora, "{0:dd/MM/yyyy HH:mm}", "{0:dd/MM/yyyy}")}
        If width > 0 Then c.Width = width : c.MinWidth = Math.Min(width, 60)
        Return c
    End Function

    ''' <summary>Columna de checkbox de ancho fijo (editable según ReadOnly del grid).</summary>
    Public Function ColCheck(field As String, header As String,
                             Optional width As Integer = 36) As GridViewCheckBoxColumn
        Return New GridViewCheckBoxColumn(field) With {
            .HeaderText = header, .FieldName = field, .Width = width, .MaxWidth = width}
    End Function

    ''' <summary>Muestra el valor completo como tooltip cuando el texto de la celda
    ''' de datos está recortado (no cabe en el ancho de la celda).</summary>
    Private Sub OnCellToolTip(sender As Object, e As ToolTipTextNeededEventArgs)
        Dim cell = TryCast(sender, GridDataCellElement)
        If cell Is Nothing OrElse cell.RowInfo Is Nothing Then Return
        Dim texto = cell.Text
        If String.IsNullOrEmpty(texto) Then Return
        Dim disponible = cell.Size.Width - 6   ' descuenta padding interno aprox.
        Dim anchoTexto = TextRenderer.MeasureText(texto, cell.Font).Width
        If anchoTexto > disponible Then e.ToolTipText = texto
    End Sub

End Module
