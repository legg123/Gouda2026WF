Imports Telerik.WinControls.UI

''' <summary>Alta/edición de un recurso (REC_RECURSO). Tab "Recursos" de UsuariosView.vue.</summary>
Public Class frmRecurso
    Inherits RadForm

    Private txtId, txtNombre, txtDesc, txtP1, txtP2, txtP3 As RadTextBox
    Private cboTipo As RadDropDownList

    Public Property Resultado As RecRecurso
    Public ReadOnly Property EsNuevo As Boolean

    Public Sub New(tipos As List(Of RecTipo), Optional r As RecRecurso = Nothing)
        _EsNuevo = (r Is Nothing)
        InicializarUi(tipos)
        If r IsNot Nothing Then
            txtId.Text = r.Id_Recurso.ToString()
            cboTipo.SelectedValue = r.Id_Tipo
            txtNombre.Text = r.Nombre : txtDesc.Text = r.Descripcion
            txtP1.Text = r.Param1 : txtP2.Text = r.Param2 : txtP3.Text = r.Param3
        Else
            txtId.Text = "Auto"
            If tipos.Count > 0 Then cboTipo.SelectedIndex = 0
        End If
    End Sub

    Private Sub InicializarUi(tipos As List(Of RecTipo))
        Text = If(EsNuevo, "Nuevo recurso", "Editar recurso")
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False : MinimizeBox = False
        ClientSize = New Size(460, 330)

        Controls.Add(Etiqueta("ID", 20, 16))
        txtId = Caja(20, 36, 90) : txtId.ReadOnly = True
        Controls.Add(txtId)

        Controls.Add(Etiqueta("Tipo de recurso", 130, 16))
        cboTipo = New RadDropDownList With {.DropDownStyle = Telerik.WinControls.RadDropDownStyle.DropDownList,
            .Location = New Point(130, 36), .Width = 290}
        cboTipo.DataSource = tipos
        cboTipo.DisplayMember = "Nombre"
        cboTipo.ValueMember = "Id_Tipo"
        Controls.Add(cboTipo)

        Controls.Add(Etiqueta("Nombre (clave) *", 20, 76))
        txtNombre = Caja(20, 96, 400) : txtNombre.NullText = "Ej: ID_FAMILIA"
        Controls.Add(txtNombre)

        Controls.Add(Etiqueta("Descripción", 20, 136))
        txtDesc = Caja(20, 156, 400)
        Controls.Add(txtDesc)

        Controls.Add(Etiqueta("Param1", 20, 196))
        txtP1 = Caja(20, 216, 120)
        Controls.Add(txtP1)
        Controls.Add(Etiqueta("Param2", 160, 196))
        txtP2 = Caja(160, 216, 120)
        Controls.Add(txtP2)
        Controls.Add(Etiqueta("Param3", 300, 196))
        txtP3 = Caja(300, 216, 120)
        Controls.Add(txtP3)

        Dim btnGuardar As New RadButton With {.Text = "Guardar", .ForeColor = Color.FromArgb(46, 125, 50),
            .Location = New Point(252, 272), .Size = New Size(80, 30)}
        AddHandler btnGuardar.Click, AddressOf OnGuardar
        Dim btnCancelar As New RadButton With {.Text = "Cancelar", .Location = New Point(340, 272), .Size = New Size(80, 30)}
        AddHandler btnCancelar.Click, Sub() DialogResult = DialogResult.Cancel
        Controls.Add(btnGuardar) : Controls.Add(btnCancelar)
    End Sub

    Private Sub OnGuardar(sender As Object, e As EventArgs)
        If txtNombre.Text.Trim() = "" Then
            MessageBox.Show("El nombre (clave) es requerido.", "Recurso", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        If cboTipo.SelectedValue Is Nothing Then
            MessageBox.Show("Seleccione el tipo de recurso.", "Recurso", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Resultado = New RecRecurso With {
            .Id_Recurso = If(EsNuevo, 0, Convert.ToInt32(txtId.Text)),
            .Id_Tipo = Convert.ToInt32(cboTipo.SelectedValue),
            .Nombre = txtNombre.Text.Trim().ToUpperInvariant(),
            .Descripcion = txtDesc.Text.Trim(),
            .Param1 = txtP1.Text.Trim(), .Param2 = txtP2.Text.Trim(), .Param3 = txtP3.Text.Trim()}
        DialogResult = DialogResult.OK
    End Sub

    Private Function Etiqueta(t As String, x As Integer, y As Integer) As Label
        Return New Label With {.Text = t, .Location = New Point(x, y), .AutoSize = True,
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(85, 85, 85)}
    End Function

    Private Function Caja(x As Integer, y As Integer, w As Integer) As RadTextBox
        Dim t As New RadTextBox With {.Location = New Point(x, y), .Size = New Size(w, 24), .Font = New Font("Segoe UI", 10.0F)}
        Mayus.Registrar(t)
        Return t
    End Function

End Class
