Imports Microsoft.Data.SqlClient

''' <summary>
''' Acceso a datos. Replica la autenticación de GoudaAPI.AdminService.Authenticate
''' conectándose directamente a SQL Server (misma BD Gouda02W y misma consulta).
''' </summary>
Public Module Db

    ' Misma cadena de conexión que appsettings.json de la GoudaAPI.
    Public ConnectionString As String =
        "Server=25.49.28.98,1434;Database=Gouda02W;User Id=Cremeria;Password=admon;" &
        "TrustServerCertificate=True;Packet Size=512;Connect Timeout=15;"

    ''' <summary>
    ''' Valida credenciales contra la tabla USUARIOS. Devuelve el usuario o Nothing.
    ''' Réplica de:
    '''   WHERE Id_Usuario=@login AND Activo=1
    '''     AND (PassWord=@password OR PassWord IS NULL OR PassWord='')
    ''' esAdmin = USASQL no vacío.
    ''' </summary>
    Public Function Authenticate(login As String, password As String) As UsuarioInfo
        Const sql As String =
            "SELECT RTRIM(Id_Usuario) AS Id_Usuario, RTRIM(N_Usuario) AS N_Usuario, " &
            "       RTRIM(ISNULL(Puesto,'')) AS Puesto, RTRIM(ISNULL(USASQL,'')) AS USASQL " &
            "FROM USUARIOS " &
            "WHERE RTRIM(Id_Usuario)=@login AND Activo=1 " &
            "  AND (RTRIM(PassWord)=@password OR PassWord IS NULL OR RTRIM(PassWord)='')"

        Using con As New SqlConnection(ConnectionString)
            con.Open()
            Using cmd As New SqlCommand(sql, con)
                cmd.Parameters.AddWithValue("@login", login)
                cmd.Parameters.AddWithValue("@password", password)
                Using rd = cmd.ExecuteReader()
                    If rd.Read() Then
                        Dim usasql = rd.GetString(rd.GetOrdinal("USASQL"))
                        Return New UsuarioInfo With {
                            .IdUsuario = rd.GetString(rd.GetOrdinal("Id_Usuario")),
                            .NUsuario = rd.GetString(rd.GetOrdinal("N_Usuario")),
                            .Puesto = rd.GetString(rd.GetOrdinal("Puesto")),
                            .EsAdmin = Not String.IsNullOrEmpty(usasql)
                        }
                    End If
                End Using
            End Using
        End Using
        Return Nothing
    End Function

End Module
