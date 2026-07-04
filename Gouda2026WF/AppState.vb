''' <summary>
''' Información del usuario autenticado, equivalente al objeto que devuelve
''' /api/auth/login en la GoudaAPI (LoginResponse).
''' </summary>
Public Class UsuarioInfo
    Public Property IdUsuario As String      ' Id_Usuario (login)
    Public Property NUsuario As String       ' N_Usuario (nombre para mostrar)
    Public Property EsAdmin As Boolean        ' USASQL no vacío => administrador
    Public Property Puesto As String

    Public ReadOnly Property Iniciales As String
        Get
            If String.IsNullOrWhiteSpace(NUsuario) Then Return "?"
            Dim partes = NUsuario.Trim().Split(" "c)
            Dim s = ""
            For Each p In partes
                If p.Length > 0 Then s &= Char.ToUpper(p(0))
                If s.Length >= 2 Then Exit For
            Next
            Return s
        End Get
    End Property
End Class

''' <summary>Estado global de la sesión actual.</summary>
Public Module AppState
    Public Usuario As UsuarioInfo
End Module
