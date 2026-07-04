Imports Telerik.WinControls.UI

''' <summary>
''' Mayúsculas globales: si Config.Datos.Mayusculas está activo, los campos de
''' texto registrados convierten lo que se teclea a MAYÚSCULAS (excepto los de
''' contraseña). La bandera se lee dinámicamente, así que el cambio aplica en vivo.
''' </summary>
Public Module Mayus

    Public ReadOnly Property Activo As Boolean
        Get
            Return Config.Datos.Mayusculas
        End Get
    End Property

    ''' <summary>Registra un RadTextBox para respetar la configuración de mayúsculas.</summary>
    Public Sub Registrar(txt As RadTextBox)
        If txt Is Nothing Then Return
        AddHandler txt.KeyPress, AddressOf OnKeyPress
    End Sub

    Private Sub OnKeyPress(sender As Object, e As KeyPressEventArgs)
        Dim txt = TryCast(sender, RadTextBox)
        ' Nunca forzar mayúsculas en campos de contraseña.
        If txt IsNot Nothing AndAlso txt.PasswordChar <> ChrW(0) Then Return
        If Activo AndAlso Not Char.IsControl(e.KeyChar) Then
            e.KeyChar = Char.ToUpper(e.KeyChar)
        End If
    End Sub

End Module
