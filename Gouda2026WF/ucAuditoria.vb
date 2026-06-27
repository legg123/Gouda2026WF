Imports Telerik.WinControls.UI

''' <summary>
''' Administración → Auditoría (recurso 33). Solo consulta de REC_AUTORIZACIONES
''' vía sp_Auditoria: rango de fechas + filtros opcionales (recurso/generó/autorizó).
''' </summary>
Public Class ucAuditoria
    Inherits ucModulo

    Private dtDe, dtA As RadDateTimePicker
    Private cboRecurso, cboGenero, cboAutorizo As RadDropDownList
    Private grid As RadGridView

    Public Sub New()
        ConstruirShell("Auditoría de Autorizaciones")
        ConstruirToolbar()
        ConstruirGrid()
        AgregarCerrar()
        CargarCombos()
        Estado("Defina el rango y pulse Consultar.")
    End Sub

    Private Sub ConstruirToolbar()
        _flowToolbar.Controls.Add(Etiqueta("De:"))
        dtDe = New RadDateTimePicker With {.Width = 110, .Value = Date.Today.AddDays(-7), .Margin = New Padding(2, 2, 8, 2),
            .Format = DateTimePickerFormat.Custom, .CustomFormat = "dd/MM/yyyy"}
        _flowToolbar.Controls.Add(dtDe)
        _flowToolbar.Controls.Add(Etiqueta("A:"))
        dtA = New RadDateTimePicker With {.Width = 110, .Value = Date.Today, .Margin = New Padding(2, 2, 8, 2),
            .Format = DateTimePickerFormat.Custom, .CustomFormat = "dd/MM/yyyy"}
        _flowToolbar.Controls.Add(dtA)

        _flowToolbar.Controls.Add(Etiqueta("Recurso:"))
        cboRecurso = Combo(150)
        _flowToolbar.Controls.Add(cboRecurso)
        _flowToolbar.Controls.Add(Etiqueta("Generó:"))
        cboGenero = Combo(150)
        _flowToolbar.Controls.Add(cboGenero)
        _flowToolbar.Controls.Add(Etiqueta("Autorizó:"))
        cboAutorizo = Combo(150)
        _flowToolbar.Controls.Add(cboAutorizo)

        _flowToolbar.Controls.Add(SepTool())
        _flowToolbar.Controls.Add(BotonTool("Consultar", Navy, AddressOf OnConsultar))
    End Sub

    Private Sub ConstruirGrid()
        grid = New RadGridView()
        GridBase.Configurar(grid)
        grid.Columns.Add(GridBase.ColFecha("Fecha", "Fecha", 130, hora:=True))
        grid.Columns.Add(GridBase.ColTxt("Pantalla", "Pantalla", 170))
        grid.Columns.Add(GridBase.ColTxt("Genero", "Generó", 150))
        grid.Columns.Add(GridBase.ColTxt("Autorizo", "Autorizó", 150))
        Dim colDesc = GridBase.ColTxt("Descripcion", "Descripción")
        colDesc.MinWidth = 200
        grid.Columns.Add(colDesc)
        _body.Padding = New Padding(0)
        _body.Controls.Add(grid)
    End Sub

    Private Sub CargarCombos()
        Try
            Cursor = Cursors.WaitCursor
            BindCombo(cboRecurso, Admin.AuditoriaRecursos())
            Dim us = Admin.AuditoriaUsuarios()
            BindCombo(cboGenero, us)
            BindCombo(cboAutorizo, Admin.AuditoriaUsuarios())
        Catch ex As Exception
            Estado("No se pudieron cargar los combos: " & ex.Message)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    Private Sub OnConsultar(sender As Object, e As EventArgs)
        Try
            Cursor = Cursors.WaitCursor
            Dim de = dtDe.Value.Date
            Dim a = dtA.Value.Date.AddDays(1).AddSeconds(-1)
            Dim idRec As Integer? = Nothing
            Dim rid = TryCast(cboRecurso.SelectedValue, String)
            If Not String.IsNullOrEmpty(rid) Then idRec = Convert.ToInt32(rid)
            Dim origen = TryCast(cboGenero.SelectedValue, String)
            Dim autoriz = TryCast(cboAutorizo.SelectedValue, String)
            Dim datos = Admin.ConsultarAuditoria(de, a, idRec, origen, autoriz)
            grid.DataSource = datos
            Estado($"{datos.Count} registros.")
        Catch ex As Exception
            MessageBox.Show("Error al consultar la auditoría: " & ex.Message, "Auditoría", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            Cursor = Cursors.Default
        End Try
    End Sub

    ' ── Helpers ──────────────────────────────────────────────────────
    Private Function Etiqueta(t As String) As Label
        Return New Label With {.Text = t, .AutoSize = True, .ForeColor = Color.FromArgb(85, 85, 85),
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .Margin = New Padding(6, 9, 2, 2)}
    End Function

    Private Function Combo(w As Integer) As RadDropDownList
        Return New RadDropDownList With {.DropDownStyle = Telerik.WinControls.RadDropDownStyle.DropDownList,
            .Width = w, .Margin = New Padding(2, 4, 8, 2)}
    End Function

    Private Sub BindCombo(cbo As RadDropDownList, datos As List(Of ComboItem))
        cbo.DataSource = datos
        cbo.DisplayMember = "Texto"
        cbo.ValueMember = "Id"
        cbo.SelectedIndex = 0
    End Sub

End Class
