Imports System.Data
Imports Microsoft.Data.SqlClient

''' <summary>Permisos de un usuario sobre un recurso.</summary>
Public Class RecursoPermiso
    Public Property Read As Boolean
    Public Property Write As Boolean
    Public Property Delete As Boolean
    Public Property Insert As Boolean
    Public Property Autoriza As Boolean
End Class

''' <summary>Información de bloqueo de un registro.</summary>
Public Class BloqueoInfo
    Public Property Bloqueado As Boolean
    Public Property Id_Usuario As String
    Public Property N_Usuario As String
End Class

''' <summary>
''' Seguridad: permisos (REC_PERMISORECURSO) y bloqueo de registros
''' (REC_BLOQUEO). Réplica de GoudaAPI.SeguridadService.
''' Id_Permiso: 1=Read 2=Write 3=Delete 4=Insert 5=Autoriza.
''' </summary>
Public Module Seguridad

    Private Function Con() As SqlConnection
        Return New SqlConnection(Db.ConnectionString)
    End Function

    ' ── Permisos ─────────────────────────────────────────────────────
    Public Function GetPermisos(idUsuario As String, idRecurso As Integer) As RecursoPermiso
        Dim set_ As New HashSet(Of Integer)
        Using c = Con()
            c.Open()
            Using cmd As New SqlCommand(
                "SELECT Id_Permiso FROM REC_PERMISORECURSO WHERE RTRIM(Id_Usuario)=@u AND Id_Recurso=@r", c)
                cmd.Parameters.AddWithValue("@u", idUsuario)
                cmd.Parameters.AddWithValue("@r", idRecurso)
                Using rd = cmd.ExecuteReader()
                    While rd.Read() : set_.Add(rd.GetInt32(0)) : End While
                End Using
            End Using
        End Using
        Return New RecursoPermiso With {
            .Read = set_.Contains(1), .Write = set_.Contains(2), .Delete = set_.Contains(3),
            .Insert = set_.Contains(4), .Autoriza = set_.Contains(5)}
    End Function

    ' ── Bloqueo ──────────────────────────────────────────────────────
    Public Function CheckBloqueo(idRecurso As Integer, valor1 As Integer) As BloqueoInfo
        Using c = Con()
            c.Open()
            Using cmd As New SqlCommand(
                "SELECT RTRIM(B.Id_Usuario) AS Id_Usuario, RTRIM(ISNULL(U.N_Usuario,'')) AS N_Usuario " &
                "FROM REC_BLOQUEO B LEFT JOIN USUARIOS U ON RTRIM(U.Id_Usuario)=RTRIM(B.Id_Usuario) " &
                "WHERE B.Id_Recurso=@r AND B.Valor1=@v", c)
                cmd.Parameters.AddWithValue("@r", idRecurso)
                cmd.Parameters.AddWithValue("@v", valor1)
                Using rd = cmd.ExecuteReader()
                    If rd.Read() Then
                        Return New BloqueoInfo With {
                            .Bloqueado = True,
                            .Id_Usuario = rd.GetString(0),
                            .N_Usuario = rd.GetString(1)}
                    End If
                End Using
            End Using
        End Using
        Return New BloqueoInfo With {.Bloqueado = False}
    End Function

    Public Sub AdquirirBloqueo(idUsuario As String, idRecurso As Integer, valor1 As Integer, valor1Anterior As Integer)
        Using c = Con()
            c.Open()
            ' 1. Liberar el anterior
            If valor1Anterior > 0 Then
                Ejecutar(c, "DELETE FROM REC_BLOQUEO WHERE RTRIM(Id_Usuario)=@u AND Id_Recurso=@r AND Valor1=@va",
                         idUsuario, idRecurso, ("@va", valor1Anterior))
            End If
            ' 2. ¿Ya está bloqueado por otro?
            Dim existe As Object
            Using cmd As New SqlCommand("SELECT RTRIM(Id_Usuario) FROM REC_BLOQUEO WHERE Id_Recurso=@r AND Valor1=@v", c)
                cmd.Parameters.AddWithValue("@r", idRecurso)
                cmd.Parameters.AddWithValue("@v", valor1)
                existe = cmd.ExecuteScalar()
            End Using
            ' 3. Insertar si está libre
            If existe Is Nothing Then
                Using cmd As New SqlCommand(
                    "INSERT INTO REC_BLOQUEO (Id_Usuario, Id_Recurso, Valor1, Valor2) VALUES (@u,@r,@v,0)", c)
                    cmd.Parameters.AddWithValue("@u", idUsuario)
                    cmd.Parameters.AddWithValue("@r", idRecurso)
                    cmd.Parameters.AddWithValue("@v", valor1)
                    cmd.ExecuteNonQuery()
                End Using
            End If
        End Using
    End Sub

    Public Sub LiberarBloqueo(idUsuario As String, idRecurso As Integer, valor1 As Integer)
        Using c = Con()
            c.Open()
            Ejecutar(c, "DELETE FROM REC_BLOQUEO WHERE RTRIM(Id_Usuario)=@u AND Id_Recurso=@r AND Valor1=@v",
                     idUsuario, idRecurso, ("@v", valor1))
        End Using
    End Sub

    Public Sub LiberarTodosBloqueos(idUsuario As String)
        Using c = Con()
            c.Open()
            Using cmd As New SqlCommand("DELETE FROM REC_BLOQUEO WHERE RTRIM(Id_Usuario)=@u", c)
                cmd.Parameters.AddWithValue("@u", idUsuario)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Private Sub Ejecutar(c As SqlConnection, sql As String, idUsuario As String, idRecurso As Integer, extra As (nombre As String, valor As Integer))
        Using cmd As New SqlCommand(sql, c)
            cmd.Parameters.AddWithValue("@u", idUsuario)
            cmd.Parameters.AddWithValue("@r", idRecurso)
            cmd.Parameters.AddWithValue(extra.nombre, extra.valor)
            cmd.ExecuteNonQuery()
        End Using
    End Sub

End Module
