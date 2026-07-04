Imports Telerik.WinControls.UI

''' <summary>Alta/edición de un usuario (USUARIOS). Réplica del editor de UsuariosView.vue.</summary>
Public Class frmUsuario
    Inherits RadForm

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)

    Private txtId, txtNombre, txtPuesto, txtCedula, txtUsasql, txtPass As RadTextBox
    Private chkActivo As RadCheckBox

    Public Property Resultado As Usuario
    Public Property Password As String = ""
    Public ReadOnly Property EsNuevo As Boolean

    Public Sub New(Optional u As Usuario = Nothing)
        _EsNuevo = (u Is Nothing)
        InicializarUi()
        If u IsNot Nothing Then
            txtId.Text = u.Id_Usuario : txtNombre.Text = u.N_Usuario
            txtPuesto.Text = u.Puesto : txtCedula.Text = u.Cedula
            txtUsasql.Text = u.USASQL : chkActivo.Checked = u.Activo
            txtId.ReadOnly = True
        Else
            chkActivo.Checked = True
        End If
    End Sub

    Private Sub InicializarUi()
        Text = If(EsNuevo, "Nuevo usuario", "Editar usuario")
        StartPosition = FormStartPosition.CenterParent
        FormBorderStyle = FormBorderStyle.FixedDialog
        MaximizeBox = False : MinimizeBox = False
        ClientSize = New Size(440, If(EsNuevo, 360, 320))

        Controls.Add(Etiqueta("ID de usuario (login) *", 20, 16))
        txtId = Caja(20, 36, 180)
        Controls.Add(txtId)

        Controls.Add(Etiqueta("Nombre *", 20, 70))
        txtNombre = Caja(20, 90, 400)
        Controls.Add(txtNombre)

        Controls.Add(Etiqueta("Puesto", 20, 124))
        txtPuesto = Caja(20, 144, 220)
        Controls.Add(txtPuesto)
        Controls.Add(Etiqueta("Cédula", 252, 124))
        txtCedula = Caja(252, 144, 168)
        Controls.Add(txtCedula)

        Controls.Add(Etiqueta("Usuario SQL (USASQL)  —  con valor = administrador", 20, 178))
        txtUsasql = Caja(20, 198, 220)
        Controls.Add(txtUsasql)

        chkActivo = New RadCheckBox With {.Text = "Activo", .Location = New Point(252, 200)}
        Controls.Add(chkActivo)

        Dim yBtn = 250
        If EsNuevo Then
            Controls.Add(Etiqueta("Contraseña", 20, 232))
            txtPass = Caja(20, 252, 220)
            txtPass.PasswordChar = "●"c
            Controls.Add(txtPass)
            yBtn = 300
        End If

        Dim btnGuardar As New RadButton With {.Text = "Guardar", .ForeColor = Color.FromArgb(46, 125, 50),
            .Location = New Point(252, yBtn), .Size = New Size(80, 30)}
        AddHandler btnGuardar.Click, AddressOf OnGuardar
        Dim btnCancelar As New RadButton With {.Text = "Cancelar", .Location = New Point(340, yBtn), .Size = New Size(80, 30)}
        AddHandler btnCancelar.Click, Sub() DialogResult = DialogResult.Cancel
        Controls.Add(btnGuardar)
        Controls.Add(btnCancelar)
    End Sub

    Private Sub OnGuardar(sender As Object, e As EventArgs)
        If EsNuevo AndAlso txtId.Text.Trim() = "" Then
            MessageBox.Show("El ID de usuario es requerido.", "Usuario", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        If txtNombre.Text.Trim() = "" Then
            MessageBox.Show("El nombre es requerido.", "Usuario", MessageBoxButtons.OK, MessageBoxIcon.Warning) : Return
        End If
        Resultado = New Usuario With {
            .Id_Usuario = txtId.Text.Trim(), .N_Usuario = txtNombre.Text.Trim(),
            .Puesto = txtPuesto.Text.Trim(), .Cedula = txtCedula.Text.Trim(),
            .USASQL = txtUsasql.Text.Trim(), .Activo = chkActivo.Checked}
        If EsNuevo Then Password = txtPass.Text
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
