Imports System.Data
Imports Microsoft.Data.SqlClient

' ── Modelos ──────────────────────────────────────────────────────────
Public Class Usuario
    Public Property Id_Usuario As String = ""
    Public Property N_Usuario As String = ""
    Public Property Activo As Boolean = True
    Public Property Puesto As String = ""
    Public Property Cedula As String = ""
    Public Property USASQL As String = ""
    Public ReadOnly Property EsAdmin As Boolean
        Get
            Return Not String.IsNullOrEmpty(USASQL)
        End Get
    End Property
End Class

Public Class AuditoriaRow
    Public Property Fecha As DateTime
    Public Property Pantalla As String = ""
    Public Property Genero As String = ""
    Public Property Autorizo As String = ""
    Public Property Descripcion As String = ""
End Class

Public Class ComboItem
    Public Property Id As String = ""
    Public Property Texto As String = ""
    Public Overrides Function ToString() As String
        Return Texto
    End Function
End Class

Public Class Compania
    Public Property Id_Compania As Integer
    Public Property N_Compania As String = ""
    Public Property Direccion As String = ""
    Public Property Colonia As String = ""
    Public Property Id_Pais As Integer
    Public Property Id_Estado As Integer
    Public Property Id_Ciudad As Integer
    Public Property N_Pais As String = ""
    Public Property N_Estado As String = ""
    Public Property N_Ciudad As String = ""
    Public Property CP As String = ""
    Public Property Telefono As String = ""
    Public Property FAX As String = ""
    Public Property RFC As String = ""
    Public Property MSKCONTB As String = ""
    Public Property MSKRFC As String = ""
    Public Property Arch_Cer As String = ""
    Public Property Arch_Key As String = ""
    Public Property Arch_Psw As String = ""
    Public Property Id_Usuario As String = ""
    ' Solo lectura (folios y series administrados por el sistema)
    Public Property Serie_Factura As String = ""
    Public Property Cons_Factura As Integer
    Public Property Cons_Nota_Cargo As Integer
    Public Property Cons_Nota_Credito As Integer
    Public Property Folio_Compras As Integer
    Public Property Folio_Envios As Integer
    Public Property Folio_Ventas As Integer
    Public Property Folio_Pedido As Integer
    Public Property Folio_Recepcion As Integer
    Public Property Serie_CFD As String = ""
    Public Property Cons_CFD As Integer
    Public Property Cons_Folios As Integer
End Class

Public Class Pais
    Public Property ID_pais As Integer
    Public Property N_Pais As String = ""
End Class

Public Class EstadoGeo
    Public Property ID_Estado As Integer
    Public Property N_Estado As String = ""
End Class

Public Class CiudadGeo
    Public Property ID_Ciudad As Integer
    Public Property N_Ciudad As String = ""
End Class

Public Class RecTipo
    Public Property Id_Tipo As Integer
    Public Property Nombre As String = ""
    Public Property Descripcion As String = ""
End Class

Public Class RecPermiso
    Public Property Id_Permiso As Integer
    Public Property Nombre As String = ""
End Class

Public Class RecRecurso
    Public Property Id_Recurso As Integer
    Public Property Id_Tipo As Integer
    Public Property N_Tipo As String = ""
    Public Property Nombre As String = ""
    Public Property Descripcion As String = ""
    Public Property Param1 As String = ""
    Public Property Param2 As String = ""
    Public Property Param3 As String = ""
End Class

Public Class PermisoRecursoRow
    Public Property Id_Recurso As Integer
    Public Property Nombre As String = ""
    Public Property Descripcion As String = ""
    Public Property Read As Boolean
    Public Property Write As Boolean
    Public Property Delete As Boolean
    Public Property Insert As Boolean
    Public Property Autoriza As Boolean
End Class

Public Class SesionRow
    Public Property Id_Sesion As Integer
    Public Property Id_Usuario As String = ""
    Public Property N_Usuario As String = ""
    Public Property Fecha_Login As DateTime
    Public Property Ultima_Act As DateTime
    Public Property IP As String = ""
End Class

''' <summary>
''' Acceso a datos de Administración. Réplica de AdminService (USUARIOS),
''' AuditoriaService (sp_Auditoria) y ConfiguracionService (COMPANIAS).
''' </summary>
Public Module Admin

    Private Function Conn() As SqlConnection
        Return New SqlConnection(Db.ConnectionString)
    End Function

    Private Function Str(rd As SqlDataReader, nombre As String) As String
        Dim o = rd.GetOrdinal(nombre)
        Return If(rd.IsDBNull(o), "", Convert.ToString(rd.GetValue(o)).TrimEnd())
    End Function

    Private Function Num(rd As SqlDataReader, nombre As String) As Integer
        Dim o = rd.GetOrdinal(nombre)
        Return If(rd.IsDBNull(o), 0, Convert.ToInt32(rd.GetValue(o)))
    End Function

    ' ── USUARIOS ─────────────────────────────────────────────────────
    Public Function ListarUsuarios() As List(Of Usuario)
        Dim l As New List(Of Usuario)
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand(
                "SELECT RTRIM(Id_Usuario) AS Id_Usuario, RTRIM(N_Usuario) AS N_Usuario, Activo, " &
                "RTRIM(ISNULL(Puesto,'')) AS Puesto, RTRIM(ISNULL(Cedula,'')) AS Cedula, " &
                "RTRIM(ISNULL(USASQL,'')) AS USASQL FROM USUARIOS ORDER BY N_Usuario", c)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New Usuario With {.Id_Usuario = Str(rd, "Id_Usuario"), .N_Usuario = Str(rd, "N_Usuario"),
                            .Activo = Convert.ToBoolean(rd("Activo")), .Puesto = Str(rd, "Puesto"),
                            .Cedula = Str(rd, "Cedula"), .USASQL = Str(rd, "USASQL")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function ExisteUsuario(id As String) As Boolean
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand("SELECT COUNT(1) FROM USUARIOS WHERE RTRIM(Id_Usuario)=@id", c)
                cmd.Parameters.AddWithValue("@id", id.Trim())
                Return Convert.ToInt32(cmd.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    Public Function CrearUsuario(u As Usuario, password As String) As Boolean
        If ExisteUsuario(u.Id_Usuario) Then Return False
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand(
                "INSERT INTO USUARIOS (Id_Usuario, N_Usuario, PassWord, Activo, Puesto, Cedula, USASQL, PWSSQL) " &
                "VALUES (@id,@n,@pw,@act,@pue,@ced,@usq,'')", c)
                cmd.Parameters.AddWithValue("@id", u.Id_Usuario.Trim())
                cmd.Parameters.AddWithValue("@n", u.N_Usuario.Trim())
                cmd.Parameters.AddWithValue("@pw", If(String.IsNullOrEmpty(password), CObj(DBNull.Value), password))
                cmd.Parameters.AddWithValue("@act", u.Activo)
                cmd.Parameters.AddWithValue("@pue", u.Puesto)
                cmd.Parameters.AddWithValue("@ced", u.Cedula)
                cmd.Parameters.AddWithValue("@usq", u.USASQL)
                cmd.ExecuteNonQuery()
            End Using
        End Using
        Return True
    End Function

    Public Function ActualizarUsuario(u As Usuario) As Boolean
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand(
                "UPDATE USUARIOS SET N_Usuario=@n, Activo=@act, Puesto=@pue, Cedula=@ced, USASQL=@usq " &
                "WHERE RTRIM(Id_Usuario)=@id", c)
                cmd.Parameters.AddWithValue("@n", u.N_Usuario.Trim())
                cmd.Parameters.AddWithValue("@act", u.Activo)
                cmd.Parameters.AddWithValue("@pue", u.Puesto)
                cmd.Parameters.AddWithValue("@ced", u.Cedula)
                cmd.Parameters.AddWithValue("@usq", u.USASQL)
                cmd.Parameters.AddWithValue("@id", u.Id_Usuario.Trim())
                Return cmd.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

    Public Function CambiarPassword(id As String, nuevo As String) As Boolean
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand("UPDATE USUARIOS SET PassWord=@pw WHERE RTRIM(Id_Usuario)=@id", c)
                cmd.Parameters.AddWithValue("@pw", nuevo)
                cmd.Parameters.AddWithValue("@id", id.Trim())
                Return cmd.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

    ' ── AUDITORÍA (sp_Auditoria) ─────────────────────────────────────
    Public Function ConsultarAuditoria(de As DateTime, a As DateTime, idRecurso As Integer?,
                                        idOrigen As String, idAutorizo As String) As List(Of AuditoriaRow)
        Dim l As New List(Of AuditoriaRow)
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand("sp_Auditoria", c) With {.CommandType = CommandType.StoredProcedure, .CommandTimeout = 60}
                cmd.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = CShort(0)
                cmd.Parameters.Add("@de", SqlDbType.DateTime).Value = de
                cmd.Parameters.Add("@a", SqlDbType.DateTime).Value = a
                cmd.Parameters.Add("@Id_Recurso", SqlDbType.Int).Value = If(idRecurso.HasValue, CObj(idRecurso.Value), DBNull.Value)
                cmd.Parameters.Add("@Id_UsuarioOrigen", SqlDbType.VarChar, 50).Value = If(String.IsNullOrWhiteSpace(idOrigen), CObj(DBNull.Value), idOrigen.Trim())
                cmd.Parameters.Add("@Id_UsuarioAutorizo", SqlDbType.VarChar, 50).Value = If(String.IsNullOrWhiteSpace(idAutorizo), CObj(DBNull.Value), idAutorizo.Trim())
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New AuditoriaRow With {.Fecha = Convert.ToDateTime(rd("Fecha")),
                            .Pantalla = Str(rd, "Pantalla"), .Genero = Str(rd, "Genero"),
                            .Autorizo = Str(rd, "Autorizo"), .Descripcion = Str(rd, "Descripcion")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function AuditoriaRecursos() As List(Of ComboItem)
        Dim l As New List(Of ComboItem) From {New ComboItem With {.Id = "", .Texto = "(Todos)"}}
        SpAuditoriaCombo(1, l, "Id_Recurso", "Nombre")
        Return l
    End Function

    Public Function AuditoriaUsuarios() As List(Of ComboItem)
        Dim l As New List(Of ComboItem) From {New ComboItem With {.Id = "", .Texto = "(Todos)"}}
        SpAuditoriaCombo(2, l, "Id_Usuario", "N_Usuario")
        Return l
    End Function

    Private Sub SpAuditoriaCombo(op As Short, destino As List(Of ComboItem), colId As String, colTexto As String)
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand("sp_Auditoria", c) With {.CommandType = CommandType.StoredProcedure}
                cmd.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = op
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        destino.Add(New ComboItem With {.Id = Str(rd, colId), .Texto = Str(rd, colTexto)})
                    End While
                End Using
            End Using
        End Using
    End Sub

    ' ── CONFIGURACIÓN (COMPANIAS) ────────────────────────────────────
    Public Function ListarCompanias() As List(Of Compania)
        Dim l As New List(Of Compania)
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand(
                "SELECT [Id_Compañia] AS Id_Compania, RTRIM([N_Compañia]) AS N_Compania, RTRIM(ISNULL(RFC,'')) AS RFC " &
                "FROM COMPANIAS ORDER BY [N_Compañia]", c)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New Compania With {.Id_Compania = Num(rd, "Id_Compania"),
                            .N_Compania = Str(rd, "N_Compania"), .RFC = Str(rd, "RFC")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function ObtenerCompania(id As Integer) As Compania
        Using c = Conn()
            c.Open()
            Using cmd As New SqlCommand(
                "SELECT C.[Id_Compañia] AS Id_Compania, RTRIM([N_Compañia]) AS N_Compania, " &
                "RTRIM(ISNULL(C.Direccion,'')) AS Direccion, RTRIM(ISNULL(C.Colonia,'')) AS Colonia, " &
                "ISNULL(C.Id_Pais,0) AS Id_Pais, ISNULL(C.Id_Estado,0) AS Id_Estado, ISNULL(C.Id_Ciudad,0) AS Id_Ciudad, " &
                "RTRIM(ISNULL(PA.N_Pais,'')) AS N_Pais, RTRIM(ISNULL(ES.N_Estado,'')) AS N_Estado, RTRIM(ISNULL(CI.N_Ciudad,'')) AS N_Ciudad, " &
                "RTRIM(ISNULL(C.CP,'')) AS CP, RTRIM(ISNULL(C.Telefono,'')) AS Telefono, RTRIM(ISNULL(C.FAX,'')) AS FAX, " &
                "RTRIM(ISNULL(C.RFC,'')) AS RFC, RTRIM(ISNULL(C.MSKCONTB,'')) AS MSKCONTB, RTRIM(ISNULL(C.MSKRFC,'')) AS MSKRFC, " &
                "RTRIM(ISNULL(C.Arch_Cer,'')) AS Arch_Cer, RTRIM(ISNULL(C.Arch_Key,'')) AS Arch_Key, RTRIM(ISNULL(C.Arch_Psw,'')) AS Arch_Psw, " &
                "RTRIM(ISNULL(C.Id_Usuario,'')) AS Id_Usuario, " &
                "RTRIM(ISNULL(C.Serie_Factura,'')) AS Serie_Factura, ISNULL(C.Cons_Factura,0) AS Cons_Factura, " &
                "ISNULL(C.Cons_Nota_Cargo,0) AS Cons_Nota_Cargo, ISNULL(C.Cons_Nota_Credito,0) AS Cons_Nota_Credito, " &
                "ISNULL(C.Folio_Compras,0) AS Folio_Compras, ISNULL(C.Folio_Envios,0) AS Folio_Envios, ISNULL(C.Folio_Ventas,0) AS Folio_Ventas, " &
                "ISNULL(C.Folio_Pedido,0) AS Folio_Pedido, ISNULL(C.Folio_Recepcion,0) AS Folio_Recepcion, " &
                "RTRIM(ISNULL(C.Serie_CFD,'')) AS Serie_CFD, ISNULL(C.Cons_CFD,0) AS Cons_CFD, ISNULL(C.Cons_Folios,0) AS Cons_Folios " &
                "FROM COMPANIAS C " &
                "LEFT JOIN PAISES PA ON PA.ID_pais=C.Id_Pais " &
                "LEFT JOIN ESTADOS ES ON ES.ID_pais=C.Id_Pais AND ES.ID_Estado=C.Id_Estado " &
                "LEFT JOIN CIUDADES CI ON CI.ID_Estado=C.Id_Estado AND CI.ID_Ciudad=C.Id_Ciudad " &
                "WHERE C.[Id_Compañia]=@id", c)
                cmd.Parameters.AddWithValue("@id", id)
                Using rd = cmd.ExecuteReader()
                    If rd.Read() Then
                        Return New Compania With {.Id_Compania = Num(rd, "Id_Compania"), .N_Compania = Str(rd, "N_Compania"),
                            .Direccion = Str(rd, "Direccion"), .Colonia = Str(rd, "Colonia"),
                            .Id_Pais = Num(rd, "Id_Pais"), .Id_Estado = Num(rd, "Id_Estado"), .Id_Ciudad = Num(rd, "Id_Ciudad"),
                            .N_Pais = Str(rd, "N_Pais"), .N_Estado = Str(rd, "N_Estado"), .N_Ciudad = Str(rd, "N_Ciudad"),
                            .CP = Str(rd, "CP"), .Telefono = Str(rd, "Telefono"), .FAX = Str(rd, "FAX"), .RFC = Str(rd, "RFC"),
                            .MSKCONTB = Str(rd, "MSKCONTB"), .MSKRFC = Str(rd, "MSKRFC"),
                            .Arch_Cer = Str(rd, "Arch_Cer"), .Arch_Key = Str(rd, "Arch_Key"), .Arch_Psw = Str(rd, "Arch_Psw"),
                            .Id_Usuario = Str(rd, "Id_Usuario"),
                            .Serie_Factura = Str(rd, "Serie_Factura"), .Cons_Factura = Num(rd, "Cons_Factura"),
                            .Cons_Nota_Cargo = Num(rd, "Cons_Nota_Cargo"), .Cons_Nota_Credito = Num(rd, "Cons_Nota_Credito"),
                            .Folio_Compras = Num(rd, "Folio_Compras"), .Folio_Envios = Num(rd, "Folio_Envios"), .Folio_Ventas = Num(rd, "Folio_Ventas"),
                            .Folio_Pedido = Num(rd, "Folio_Pedido"), .Folio_Recepcion = Num(rd, "Folio_Recepcion"),
                            .Serie_CFD = Str(rd, "Serie_CFD"), .Cons_CFD = Num(rd, "Cons_CFD"), .Cons_Folios = Num(rd, "Cons_Folios")}
                    End If
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    Public Function ActualizarCompania(c As Compania) As Boolean
        Using cn = Conn()
            cn.Open()
            Using cmd As New SqlCommand(
                "UPDATE COMPANIAS SET [N_Compañia]=@n, Direccion=@dir, Colonia=@col, Id_Pais=@pais, Id_Estado=@edo, " &
                "Id_Ciudad=@ciu, CP=@cp, Telefono=@tel, FAX=@fax, RFC=@rfc, MSKCONTB=@mc, MSKRFC=@mr, " &
                "Arch_Cer=@cer, Arch_Key=@key, Arch_Psw=@psw, Id_Usuario=@usr WHERE [Id_Compañia]=@id", cn)
                cmd.Parameters.AddWithValue("@n", c.N_Compania.Trim())
                cmd.Parameters.AddWithValue("@dir", c.Direccion)
                cmd.Parameters.AddWithValue("@col", c.Colonia)
                cmd.Parameters.AddWithValue("@pais", c.Id_Pais)
                cmd.Parameters.AddWithValue("@edo", c.Id_Estado)
                cmd.Parameters.AddWithValue("@ciu", c.Id_Ciudad)
                cmd.Parameters.AddWithValue("@cp", c.CP)
                cmd.Parameters.AddWithValue("@tel", c.Telefono)
                cmd.Parameters.AddWithValue("@fax", c.FAX)
                cmd.Parameters.AddWithValue("@rfc", c.RFC)
                cmd.Parameters.AddWithValue("@mc", c.MSKCONTB)
                cmd.Parameters.AddWithValue("@mr", c.MSKRFC)
                cmd.Parameters.AddWithValue("@cer", c.Arch_Cer)
                cmd.Parameters.AddWithValue("@key", c.Arch_Key)
                cmd.Parameters.AddWithValue("@psw", c.Arch_Psw)
                cmd.Parameters.AddWithValue("@usr", c.Id_Usuario)
                cmd.Parameters.AddWithValue("@id", c.Id_Compania)
                Return cmd.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

    ' ── LOGO de la compañía (independiente; la imagen puede pesar) ───
    Public Function ObtenerLogo(id As Integer) As Byte()
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("SELECT Logo FROM COMPANIAS WHERE [Id_Compañia]=@id", c) With {.CommandTimeout = 180}
                cmd.Parameters.AddWithValue("@id", id)
                Dim o = cmd.ExecuteScalar()
                If o Is Nothing OrElse o Is DBNull.Value Then Return Nothing
                Return CType(o, Byte())
            End Using
        End Using
    End Function

    Public Function GuardarLogo(id As Integer, datos As Byte()) As Boolean
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("UPDATE COMPANIAS SET Logo=@logo WHERE [Id_Compañia]=@id", c) With {.CommandTimeout = 180}
                cmd.Parameters.Add("@logo", SqlDbType.VarBinary).Value = If(datos Is Nothing, CObj(DBNull.Value), datos)
                cmd.Parameters.AddWithValue("@id", id)
                Return cmd.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

    ' ── GEO (sp_Paises / sp_Estados / sp_Ciudades, op=0) ─────────────
    Public Function ListarPaises() As List(Of Pais)
        Dim l As New List(Of Pais)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("sp_Paises", c) With {.CommandType = CommandType.StoredProcedure}
                cmd.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = CShort(0)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New Pais With {.ID_pais = Num(rd, "ID_pais"), .N_Pais = Str(rd, "N_Pais")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function ListarEstados(idPais As Integer) As List(Of EstadoGeo)
        Dim l As New List(Of EstadoGeo)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("sp_Estados", c) With {.CommandType = CommandType.StoredProcedure}
                cmd.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = CShort(0)
                cmd.Parameters.Add("@ID_pais", SqlDbType.Int).Value = idPais
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New EstadoGeo With {.ID_Estado = Num(rd, "ID_Estado"), .N_Estado = Str(rd, "N_Estado")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function ListarCiudades(idEstado As Integer) As List(Of CiudadGeo)
        Dim l As New List(Of CiudadGeo)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("sp_Ciudades", c) With {.CommandType = CommandType.StoredProcedure}
                cmd.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = CShort(0)
                cmd.Parameters.Add("@ID_Estado", SqlDbType.Int).Value = idEstado
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New CiudadGeo With {.ID_Ciudad = Num(rd, "ID_Ciudad"), .N_Ciudad = Str(rd, "N_Ciudad")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    ' ── RECURSOS / PERMISOS ──────────────────────────────────────────
    Public Function GetTipos() As List(Of RecTipo)
        Dim l As New List(Of RecTipo)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("SELECT Id_Tipo, Nombre, ISNULL(Descripcion,'') AS Descripcion FROM REC_TIPO ORDER BY Id_Tipo", c)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New RecTipo With {.Id_Tipo = Num(rd, "Id_Tipo"), .Nombre = Str(rd, "Nombre"), .Descripcion = Str(rd, "Descripcion")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function GetPermisosCatalogo() As List(Of RecPermiso)
        Dim l As New List(Of RecPermiso)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("SELECT Id_Permiso, Nombre FROM REC_PERMISO ORDER BY Id_Permiso", c)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New RecPermiso With {.Id_Permiso = Num(rd, "Id_Permiso"), .Nombre = Str(rd, "Nombre")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function GetRecursos() As List(Of RecRecurso)
        Dim l As New List(Of RecRecurso)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand(
                "SELECT R.Id_Recurso, R.Id_Tipo, ISNULL(T.Nombre,'') AS N_Tipo, R.Nombre, " &
                "ISNULL(R.Descripcion,'') AS Descripcion, ISNULL(R.Param1,'') AS Param1, ISNULL(R.Param2,'') AS Param2, ISNULL(R.Param3,'') AS Param3 " &
                "FROM REC_RECURSO R LEFT JOIN REC_TIPO T ON T.Id_Tipo=R.Id_Tipo ORDER BY R.Id_Recurso", c)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New RecRecurso With {.Id_Recurso = Num(rd, "Id_Recurso"), .Id_Tipo = Num(rd, "Id_Tipo"),
                            .N_Tipo = Str(rd, "N_Tipo"), .Nombre = Str(rd, "Nombre"), .Descripcion = Str(rd, "Descripcion"),
                            .Param1 = Str(rd, "Param1"), .Param2 = Str(rd, "Param2"), .Param3 = Str(rd, "Param3")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function CrearRecurso(r As RecRecurso) As Integer
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand(
                "INSERT INTO REC_RECURSO (Id_Tipo, Nombre, Descripcion, Param1, Param2, Param3) " &
                "VALUES (@t,@n,@d,@p1,@p2,@p3); SELECT CAST(SCOPE_IDENTITY() AS INT);", c)
                ParamsRecurso(cmd, r)
                Return Convert.ToInt32(cmd.ExecuteScalar())
            End Using
        End Using
    End Function

    Public Function ActualizarRecurso(r As RecRecurso) As Boolean
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand(
                "UPDATE REC_RECURSO SET Id_Tipo=@t, Nombre=@n, Descripcion=@d, Param1=@p1, Param2=@p2, Param3=@p3 WHERE Id_Recurso=@id", c)
                ParamsRecurso(cmd, r)
                cmd.Parameters.AddWithValue("@id", r.Id_Recurso)
                Return cmd.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

    Private Sub ParamsRecurso(cmd As SqlCommand, r As RecRecurso)
        cmd.Parameters.AddWithValue("@t", r.Id_Tipo)
        cmd.Parameters.AddWithValue("@n", r.Nombre.Trim())
        cmd.Parameters.AddWithValue("@d", r.Descripcion)
        cmd.Parameters.AddWithValue("@p1", r.Param1)
        cmd.Parameters.AddWithValue("@p2", r.Param2)
        cmd.Parameters.AddWithValue("@p3", r.Param3)
    End Sub

    ''' <summary>True si se eliminó; False si el recurso tiene permisos asignados.</summary>
    Public Function EliminarRecurso(id As Integer) As Boolean
        Using c = Conn() : c.Open()
            Using chk As New SqlCommand("SELECT COUNT(1) FROM REC_PERMISORECURSO WHERE Id_Recurso=@id", c)
                chk.Parameters.AddWithValue("@id", id)
                If Convert.ToInt32(chk.ExecuteScalar()) > 0 Then Return False
            End Using
            Using cmd As New SqlCommand("DELETE FROM REC_RECURSO WHERE Id_Recurso=@id", c)
                cmd.Parameters.AddWithValue("@id", id)
                Return cmd.ExecuteNonQuery() > 0
            End Using
        End Using
    End Function

    Public Function GetPermisosUsuario(idUsuario As String) As List(Of PermisoRecursoRow)
        Dim asignados As New HashSet(Of Integer)   ' clave = Id_Recurso*10 + Id_Permiso
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("SELECT Id_Recurso, Id_Permiso FROM REC_PERMISORECURSO WHERE RTRIM(Id_Usuario)=@u", c)
                cmd.Parameters.AddWithValue("@u", idUsuario.Trim())
                Using rd = cmd.ExecuteReader()
                    While rd.Read() : asignados.Add(rd.GetInt32(0) * 10 + rd.GetInt32(1)) : End While
                End Using
            End Using
        End Using
        Dim rows As New List(Of PermisoRecursoRow)
        For Each rec In GetRecursos()
            rows.Add(New PermisoRecursoRow With {.Id_Recurso = rec.Id_Recurso, .Nombre = rec.Nombre, .Descripcion = rec.Descripcion,
                .Read = asignados.Contains(rec.Id_Recurso * 10 + 1), .Write = asignados.Contains(rec.Id_Recurso * 10 + 2),
                .Delete = asignados.Contains(rec.Id_Recurso * 10 + 3), .Insert = asignados.Contains(rec.Id_Recurso * 10 + 4),
                .Autoriza = asignados.Contains(rec.Id_Recurso * 10 + 5)})
        Next
        Return rows
    End Function

    Public Sub TogglePermiso(idUsuario As String, idRecurso As Integer, idPermiso As Integer, activo As Boolean)
        Using c = Conn() : c.Open()
            If activo Then
                Using chk As New SqlCommand("SELECT COUNT(1) FROM REC_PERMISORECURSO WHERE RTRIM(Id_Usuario)=@u AND Id_Recurso=@r AND Id_Permiso=@p", c)
                    chk.Parameters.AddWithValue("@u", idUsuario.Trim()) : chk.Parameters.AddWithValue("@r", idRecurso) : chk.Parameters.AddWithValue("@p", idPermiso)
                    If Convert.ToInt32(chk.ExecuteScalar()) > 0 Then Return
                End Using
                Using ins As New SqlCommand("INSERT INTO REC_PERMISORECURSO (Id_Usuario, Id_Recurso, Id_Permiso) VALUES (@u,@r,@p)", c)
                    ins.Parameters.AddWithValue("@u", idUsuario.Trim()) : ins.Parameters.AddWithValue("@r", idRecurso) : ins.Parameters.AddWithValue("@p", idPermiso)
                    ins.ExecuteNonQuery()
                End Using
            Else
                Using del As New SqlCommand("DELETE FROM REC_PERMISORECURSO WHERE RTRIM(Id_Usuario)=@u AND Id_Recurso=@r AND Id_Permiso=@p", c)
                    del.Parameters.AddWithValue("@u", idUsuario.Trim()) : del.Parameters.AddWithValue("@r", idRecurso) : del.Parameters.AddWithValue("@p", idPermiso)
                    del.ExecuteNonQuery()
                End Using
            End If
        End Using
    End Sub

    ' ── SESIONES ─────────────────────────────────────────────────────
    Public Function GetSesionesActivas() As List(Of SesionRow)
        Dim l As New List(Of SesionRow)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand(
                "SELECT Id_Sesion, RTRIM(Id_Usuario) AS Id_Usuario, RTRIM(N_Usuario) AS N_Usuario, Fecha_Login, Ultima_Act, ISNULL(IP,'') AS IP " &
                "FROM SESIONES_ACTIVAS WHERE Activa=1 ORDER BY Ultima_Act DESC", c)
                Using rd = cmd.ExecuteReader()
                    While rd.Read()
                        l.Add(New SesionRow With {.Id_Sesion = Num(rd, "Id_Sesion"), .Id_Usuario = Str(rd, "Id_Usuario"),
                            .N_Usuario = Str(rd, "N_Usuario"), .Fecha_Login = Convert.ToDateTime(rd("Fecha_Login")),
                            .Ultima_Act = Convert.ToDateTime(rd("Ultima_Act")), .IP = Str(rd, "IP")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Sub ForzarCierre(idUsuario As String)
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("UPDATE SESIONES_ACTIVAS SET Activa=0 WHERE RTRIM(Id_Usuario)=@u AND Activa=1", c)
                cmd.Parameters.AddWithValue("@u", idUsuario.Trim()) : cmd.ExecuteNonQuery()
            End Using
            Using cmd As New SqlCommand("DELETE FROM REC_BLOQUEO WHERE RTRIM(Id_Usuario)=@u", c)
                cmd.Parameters.AddWithValue("@u", idUsuario.Trim()) : cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    Public Function LimpiarHistorial() As Integer
        Using c = Conn() : c.Open()
            Using cmd As New SqlCommand("DELETE FROM SESIONES_ACTIVAS WHERE Activa=0 AND DATEDIFF(DAY, Fecha_Login, GETDATE()) > 30", c)
                Return cmd.ExecuteNonQuery()
            End Using
        End Using
    End Function

End Module
