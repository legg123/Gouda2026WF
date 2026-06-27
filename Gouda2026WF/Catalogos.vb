Imports System.Data
Imports Microsoft.Data.SqlClient

''' <summary>Familia de productos (catálogo FAMILIAS, recurso 1).</summary>
Public Class Familia
    Public Property Id_Familia As Integer
    Public Property N_Familia As String = ""
End Class

''' <summary>Unidad de medida (catálogo UNIDADES, recurso 2).</summary>
Public Class Unidad
    Public Property Id_Unidad As Integer
    Public Property N_UnidadAbr As String = ""
    Public Property N_Unidad As String = ""
    Public Property Decimales As Integer = 2
End Class

''' <summary>
''' Acceso a datos de catálogos. Familias pasa por el SP dbo.sp_Familias
''' (@operacion): 0=lista(@q) 1=consulta(@Id_Familia) 2=alta(@N_Familia)→Id
''' 3=update→Afectadas 4=baja→Resultado(1=ok / 0=tiene productos).
''' Réplica de GoudaAPI.CatalogosService.
''' </summary>
Public Module Catalogos

    Private Function NuevaConexion() As SqlConnection
        Return New SqlConnection(Db.ConnectionString)
    End Function

    Private Function Cmd(con As SqlConnection, op As Short) As SqlCommand
        Dim c As New SqlCommand("dbo.sp_Familias", con) With {.CommandType = CommandType.StoredProcedure}
        c.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = op
        Return c
    End Function

    ''' <summary>op=0 — lista de familias, filtro opcional por nombre.</summary>
    Public Function ListarFamilias(Optional q As String = Nothing) As List(Of Familia)
        Dim lista As New List(Of Familia)
        Using con = NuevaConexion()
            con.Open()
            Using c = Cmd(con, 0)
                c.Parameters.Add("@q", SqlDbType.VarChar, 200).Value =
                    If(String.IsNullOrWhiteSpace(q), CObj(DBNull.Value), q.Trim())
                Using rd = c.ExecuteReader()
                    Dim oId = rd.GetOrdinal("Id_Familia")
                    Dim oNom = rd.GetOrdinal("N_Familia")
                    While rd.Read()
                        lista.Add(New Familia With {
                            .Id_Familia = rd.GetInt32(oId),
                            .N_Familia = rd.GetString(oNom)})
                    End While
                End Using
            End Using
        End Using
        Return lista
    End Function

    ''' <summary>op=1 — consulta una familia por id (Nothing si no existe).</summary>
    Public Function ObtenerFamilia(id As Integer) As Familia
        Using con = NuevaConexion()
            con.Open()
            Using c = Cmd(con, 1)
                c.Parameters.Add("@Id_Familia", SqlDbType.Int).Value = id
                Using rd = c.ExecuteReader()
                    If rd.Read() Then
                        Return New Familia With {
                            .Id_Familia = rd.GetInt32(rd.GetOrdinal("Id_Familia")),
                            .N_Familia = rd.GetString(rd.GetOrdinal("N_Familia"))}
                    End If
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    ''' <summary>op=2 — alta. Devuelve el Id_Familia generado.</summary>
    Public Function CrearFamilia(nombre As String) As Integer
        Using con = NuevaConexion()
            con.Open()
            Using c = Cmd(con, 2)
                c.Parameters.Add("@N_Familia", SqlDbType.VarChar, 100).Value = nombre.Trim()
                Return Convert.ToInt32(c.ExecuteScalar())
            End Using
        End Using
    End Function

    ''' <summary>op=3 — actualización. True si afectó algún renglón.</summary>
    Public Function ActualizarFamilia(id As Integer, nombre As String) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = Cmd(con, 3)
                c.Parameters.Add("@Id_Familia", SqlDbType.Int).Value = id
                c.Parameters.Add("@N_Familia", SqlDbType.VarChar, 100).Value = nombre.Trim()
                Return Convert.ToInt32(c.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    ''' <summary>op=4 — baja. True si se eliminó; False si tiene productos asociados.</summary>
    Public Function EliminarFamilia(id As Integer) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = Cmd(con, 4)
                c.Parameters.Add("@Id_Familia", SqlDbType.Int).Value = id
                Return Convert.ToInt32(c.ExecuteScalar()) = 1
            End Using
        End Using
    End Function

    ' ── Helper genérico de SP ─────────────────────────────────────────
    Private Function CmdSp(con As SqlConnection, sp As String, op As Short) As SqlCommand
        Dim c As New SqlCommand(sp, con) With {.CommandType = CommandType.StoredProcedure}
        c.Parameters.Add("@operacion", SqlDbType.SmallInt).Value = op
        Return c
    End Function

    Private Function S(rd As SqlDataReader, nombre As String) As String
        Dim o = rd.GetOrdinal(nombre)
        Return If(rd.IsDBNull(o), "", Convert.ToString(rd.GetValue(o)).TrimEnd())
    End Function

    ' ── UNIDADES (dbo.sp_Unidades @operacion 0-4) ─────────────────────
    ''' <summary>op=0 — lista de unidades, filtro opcional.</summary>
    Public Function ListarUnidades(Optional q As String = Nothing) As List(Of Unidad)
        Dim lista As New List(Of Unidad)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "dbo.sp_Unidades", 0)
                c.Parameters.Add("@q", SqlDbType.VarChar, 200).Value =
                    If(String.IsNullOrWhiteSpace(q), CObj(DBNull.Value), q.Trim())
                Using rd = c.ExecuteReader()
                    While rd.Read()
                        lista.Add(LeerUnidad(rd))
                    End While
                End Using
            End Using
        End Using
        Return lista
    End Function

    ''' <summary>op=1 — consulta una unidad por id (Nothing si no existe).</summary>
    Public Function ObtenerUnidad(id As Integer) As Unidad
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "dbo.sp_Unidades", 1)
                c.Parameters.Add("@ID_Unidad", SqlDbType.Int).Value = id
                Using rd = c.ExecuteReader()
                    If rd.Read() Then Return LeerUnidad(rd)
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    Private Function LeerUnidad(rd As SqlDataReader) As Unidad
        Return New Unidad With {
            .Id_Unidad = rd.GetInt32(rd.GetOrdinal("ID_Unidad")),
            .N_UnidadAbr = S(rd, "N_UnidadAbr"),
            .N_Unidad = S(rd, "N_Unidad"),
            .Decimales = Convert.ToInt32(rd.GetValue(rd.GetOrdinal("Decimales")))}
    End Function

    ''' <summary>op=2 — alta. Devuelve el ID_Unidad generado.</summary>
    Public Function CrearUnidad(u As Unidad) As Integer
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "dbo.sp_Unidades", 2)
                c.Parameters.Add("@N_UnidadAbr", SqlDbType.VarChar, 50).Value = u.N_UnidadAbr.Trim()
                c.Parameters.Add("@N_Unidad", SqlDbType.VarChar, 100).Value = u.N_Unidad.Trim()
                c.Parameters.Add("@Decimales", SqlDbType.Int).Value = u.Decimales
                Return Convert.ToInt32(c.ExecuteScalar())
            End Using
        End Using
    End Function

    ''' <summary>op=3 — actualización. True si afectó algún renglón.</summary>
    Public Function ActualizarUnidad(u As Unidad) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "dbo.sp_Unidades", 3)
                c.Parameters.Add("@ID_Unidad", SqlDbType.Int).Value = u.Id_Unidad
                c.Parameters.Add("@N_UnidadAbr", SqlDbType.VarChar, 50).Value = u.N_UnidadAbr.Trim()
                c.Parameters.Add("@N_Unidad", SqlDbType.VarChar, 100).Value = u.N_Unidad.Trim()
                c.Parameters.Add("@Decimales", SqlDbType.Int).Value = u.Decimales
                Return Convert.ToInt32(c.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    ''' <summary>op=4 — baja. True si se eliminó; False si tiene dependencias.</summary>
    Public Function EliminarUnidad(id As Integer) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "dbo.sp_Unidades", 4)
                c.Parameters.Add("@ID_Unidad", SqlDbType.Int).Value = id
                Return Convert.ToInt32(c.ExecuteScalar()) = 1
            End Using
        End Using
    End Function

End Module
