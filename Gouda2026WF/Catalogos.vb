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

''' <summary>Producto (catálogo PRODUCTOS, recurso 7).</summary>
Public Class Producto
    Public Property Id_Producto As Integer
    Public Property C_Producto As String = ""
    Public Property N_Producto As String = ""
    Public Property Id_Familia As Integer
    Public Property N_Familia As String = ""
    Public Property Id_IvaVenta As Integer
    Public Property N_IvaVenta As String = ""
    Public Property Id_IvaCompra As Integer
    Public Property N_IvaCompra As String = ""
    Public Property Id_Unidad_Inv As Integer
    Public Property N_UnidadInv As String = ""
    Public Property Id_Unidad_Costo As Integer
    Public Property N_UnidadCosto As String = ""
    Public Property PrecioVenta As Decimal
    Public Property Descuento As Decimal
    Public Property PrecioCompra As Decimal
    Public Property PesoProm As Decimal
    Public Property VarPeso As Decimal
    Public Property Id_IEPS As Integer
    Public Property N_IEPS As String = ""
    Public Property DesActivo As Boolean
    Public Property Almacenable As Boolean = True
    Public Property LotesInv As Boolean = True
    Public Property Ped_Numero As String = "S/N"
    Public Property Ped_Fecha As Date = New Date(1900, 1, 1)
    Public Property Ped_Aduana As String = "S/A"
End Class

Public Class TablaIva
    Public Property Id_Iva As Integer
    Public Property P_Iva As Decimal
    Public Property N_Iva As String = ""
End Class

Public Class TablaIeps
    Public Property Id_IEPS As Integer
    Public Property P_IEPS As Decimal
    Public Property N_IEPS As String = ""
End Class

''' <summary>PRODUCTOS_APP (1:1 con PRODUCTOS) — pestaña Imagen.</summary>
Public Class ProductoApp
    Public Property Id_Producto As Integer
    Public Property N_Producto As String = ""
    Public Property Origen As String = ""
    Public Property Presentacion As String = ""
    Public Property Tipo As String = ""
    Public Property Marca As String = ""
    Public Property Caracteristicas As String = ""
    Public Property ImagenCH As Byte()
    Public Property ImagenGR As Byte()
End Class

''' <summary>Precio de un cliente para un producto (PROD_CLIENTE visto por producto) — pestaña Clientes.</summary>
Public Class PrecioClienteProd
    Public Property Marcado As Boolean
    Public Property Id_Cliente As Integer
    Public Property N_Cliente As String = ""
    Public Property Cve_Cliente As String = "S/C"
    Public Property Precio_Lista As Decimal
    Public Property Und_Venta As String = ""
    Public Property Plazo_Rep As Integer
    Public Property Fh_Actualizacion As Date = New Date(1900, 1, 1)
    Public Property Descuento As Decimal
    Public Property ProdDesc As Boolean
    Public Property Fh_Vencimiento As Date = Date.Today
    Public Property Unidad_Venta As Integer
End Class

''' <summary>Precio de un proveedor para un producto (PROD_PROVEED visto por producto, solo lectura) — pestaña Proveedores.</summary>
Public Class PrecioProveedorProd
    Public Property Id_Proveedor As Integer
    Public Property N_Proveedor As String = ""
    Public Property Cve_Proveedor As String = "S/C"
    Public Property Precio_Lista As Decimal
    Public Property Und_Venta As String = ""
    Public Property Plazo_Rep As Integer
    Public Property Fh_Actualizacion As Date = New Date(1900, 1, 1)
End Class

''' <summary>Cliente disponible para asignar a un producto (lookup pestaña Clientes).</summary>
Public Class ClienteLista
    Public Property Id_Cliente As Integer
    Public Property N_Cliente As String = ""
    Public Property RFC As String = ""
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

    ' ── Helpers de lectura defensiva (columna puede no venir) ─────────
    Private Function Cols(rd As SqlDataReader) As HashSet(Of String)
        Dim s As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For i = 0 To rd.FieldCount - 1 : s.Add(rd.GetName(i)) : Next
        Return s
    End Function
    Private Function SOf(rd As SqlDataReader, cs As HashSet(Of String), name As String) As String
        If Not cs.Contains(name) Then Return ""
        Dim o = rd.GetOrdinal(name) : Return If(rd.IsDBNull(o), "", Convert.ToString(rd.GetValue(o)).TrimEnd())
    End Function
    Private Function IntOf(rd As SqlDataReader, cs As HashSet(Of String), name As String) As Integer
        If Not cs.Contains(name) Then Return 0
        Dim o = rd.GetOrdinal(name) : Return If(rd.IsDBNull(o), 0, Convert.ToInt32(rd.GetValue(o)))
    End Function
    Private Function DecOf(rd As SqlDataReader, cs As HashSet(Of String), name As String) As Decimal
        If Not cs.Contains(name) Then Return 0D
        Dim o = rd.GetOrdinal(name) : Return If(rd.IsDBNull(o), 0D, Convert.ToDecimal(rd.GetValue(o)))
    End Function
    Private Function BoolOf(rd As SqlDataReader, cs As HashSet(Of String), name As String) As Boolean
        If Not cs.Contains(name) Then Return False
        Dim o = rd.GetOrdinal(name) : Return Not rd.IsDBNull(o) AndAlso Convert.ToBoolean(rd.GetValue(o))
    End Function
    Private Function DateOf(rd As SqlDataReader, cs As HashSet(Of String), name As String, def As Date) As Date
        If Not cs.Contains(name) Then Return def
        Dim o = rd.GetOrdinal(name) : Return If(rd.IsDBNull(o), def, Convert.ToDateTime(rd.GetValue(o)))
    End Function
    Private Function BytesOf(rd As SqlDataReader, cs As HashSet(Of String), name As String) As Byte()
        If Not cs.Contains(name) Then Return Nothing
        Dim o = rd.GetOrdinal(name)
        If rd.IsDBNull(o) Then Return Nothing
        Return CType(rd.GetValue(o), Byte())
    End Function

    ' ── PRODUCTOS (dbo.sp_Productos @operacion 0-4) ───────────────────
    Private Function LeerProducto(rd As SqlDataReader, cs As HashSet(Of String)) As Producto
        Return New Producto With {
            .Id_Producto = IntOf(rd, cs, "Id_Producto"), .C_Producto = SOf(rd, cs, "C_Producto"), .N_Producto = SOf(rd, cs, "N_Producto"),
            .Id_Familia = IntOf(rd, cs, "Id_Familia"), .N_Familia = SOf(rd, cs, "N_Familia"),
            .Id_IvaVenta = IntOf(rd, cs, "Id_IvaVenta"), .N_IvaVenta = SOf(rd, cs, "N_IvaVenta"),
            .Id_IvaCompra = IntOf(rd, cs, "Id_IvaCompra"),
            .Id_Unidad_Inv = IntOf(rd, cs, "Id_Unidad_Inv"), .N_UnidadInv = SOf(rd, cs, "N_UnidadAbr"),
            .Id_Unidad_Costo = IntOf(rd, cs, "Id_Unidad_Costo"),
            .PrecioVenta = DecOf(rd, cs, "PrecioVenta"), .Descuento = DecOf(rd, cs, "Descuento"), .PrecioCompra = DecOf(rd, cs, "PrecioCompra"),
            .PesoProm = DecOf(rd, cs, "PesoProm"), .VarPeso = DecOf(rd, cs, "VarPeso"),
            .Id_IEPS = IntOf(rd, cs, "Id_IEPS"), .DesActivo = BoolOf(rd, cs, "DesActivo"),
            .Almacenable = BoolOf(rd, cs, "Almacenable"), .LotesInv = BoolOf(rd, cs, "LotesInv"),
            .Ped_Numero = SOf(rd, cs, "Ped_Numero"), .Ped_Fecha = DateOf(rd, cs, "Ped_Fecha", New Date(1900, 1, 1)), .Ped_Aduana = SOf(rd, cs, "Ped_Aduana")}
    End Function

    ''' <summary>op=0 — lista de productos filtrada server-side por familia + texto, con límite.</summary>
    Public Function ListarProductos(Optional idFamilia As Integer = 0, Optional q As String = Nothing, Optional limit As Integer = 0) As List(Of Producto)
        Dim lista As New List(Of Producto)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Productos", 0)
                c.Parameters.Add("@soloActivos", SqlDbType.Bit).Value = False
                c.Parameters.Add("@idFamilia", SqlDbType.Int).Value = idFamilia
                c.Parameters.Add("@q", SqlDbType.VarChar, 200).Value = If(String.IsNullOrWhiteSpace(q), CObj(DBNull.Value), q.Trim())
                c.Parameters.Add("@limit", SqlDbType.Int).Value = limit
                Using rd = c.ExecuteReader()
                    Dim cs = Cols(rd)
                    While rd.Read() : lista.Add(LeerProducto(rd, cs)) : End While
                End Using
            End Using
        End Using
        Return lista
    End Function

    Public Function ObtenerProducto(id As Integer) As Producto
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Productos", 1)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = id
                Using rd = c.ExecuteReader()
                    If rd.Read() Then Return LeerProducto(rd, Cols(rd))
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    Private Sub ParamsProducto(c As SqlCommand, p As Producto)
        c.Parameters.AddWithValue("@C_Producto", p.C_Producto.Trim())
        c.Parameters.AddWithValue("@N_Producto", p.N_Producto.Trim())
        c.Parameters.AddWithValue("@Id_Familia", p.Id_Familia)
        c.Parameters.AddWithValue("@Id_IvaVenta", p.Id_IvaVenta)
        c.Parameters.AddWithValue("@Id_IvaCompra", p.Id_IvaCompra)
        c.Parameters.AddWithValue("@Id_Unidad_Inv", p.Id_Unidad_Inv)
        c.Parameters.AddWithValue("@Id_Unidad_Costo", p.Id_Unidad_Costo)
        c.Parameters.AddWithValue("@PrecioVenta", p.PrecioVenta)
        c.Parameters.AddWithValue("@Descuento", p.Descuento)
        c.Parameters.AddWithValue("@PrecioCompra", p.PrecioCompra)
        c.Parameters.AddWithValue("@PesoProm", p.PesoProm)
        c.Parameters.AddWithValue("@VarPeso", p.VarPeso)
        c.Parameters.AddWithValue("@Id_IEPS", If(p.Id_IEPS > 0, CObj(p.Id_IEPS), DBNull.Value))
        c.Parameters.AddWithValue("@DesActivo", p.DesActivo)
        c.Parameters.AddWithValue("@Almacenable", p.Almacenable)
        c.Parameters.AddWithValue("@LotesInv", p.LotesInv)
        c.Parameters.AddWithValue("@Ped_Numero", If(String.IsNullOrWhiteSpace(p.Ped_Numero), "S/N", p.Ped_Numero.Trim()))
        c.Parameters.AddWithValue("@Ped_Fecha", p.Ped_Fecha)
        c.Parameters.AddWithValue("@Ped_Aduana", If(String.IsNullOrWhiteSpace(p.Ped_Aduana), "S/A", p.Ped_Aduana.Trim()))
    End Sub

    Public Function CrearProducto(p As Producto) As Integer
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Productos", 2)
                ParamsProducto(c, p)
                Return Convert.ToInt32(c.ExecuteScalar())
            End Using
        End Using
    End Function

    Public Function ActualizarProducto(p As Producto) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Productos", 3)
                c.Parameters.AddWithValue("@Id_Producto", p.Id_Producto)
                ParamsProducto(c, p)
                Return Convert.ToInt32(c.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    Public Function EliminarProducto(id As Integer) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Productos", 4)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = id
                Return Convert.ToInt32(c.ExecuteScalar()) = 1
            End Using
        End Using
    End Function

    ' ── IVA / IEPS (lookups) ──────────────────────────────────────────
    Public Function ListarIva() As List(Of TablaIva)
        Dim l As New List(Of TablaIva)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Tabla_Iva", 0)
                Using rd = c.ExecuteReader()
                    Dim cs = Cols(rd)
                    While rd.Read()
                        l.Add(New TablaIva With {.Id_Iva = IntOf(rd, cs, "Id_Iva"), .P_Iva = DecOf(rd, cs, "P_Iva"), .N_Iva = SOf(rd, cs, "N_Iva")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    Public Function ListarIeps() As List(Of TablaIeps)
        Dim l As New List(Of TablaIeps)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_Tabla_IEPS", 0)
                Using rd = c.ExecuteReader()
                    Dim cs = Cols(rd)
                    While rd.Read()
                        l.Add(New TablaIeps With {.Id_IEPS = IntOf(rd, cs, "Id_IEPS"), .P_IEPS = DecOf(rd, cs, "P_IEPS"), .N_IEPS = SOf(rd, cs, "N_IEPS")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    ' ── IMAGEN / PRODUCTOS_APP (dbo.sp_ProductosImg) ──────────────────
    Public Function ObtenerProductoApp(idProducto As Integer) As ProductoApp
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosImg", 0)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                Using rd = c.ExecuteReader()
                    If rd.Read() Then
                        Dim cs = Cols(rd)
                        Return New ProductoApp With {
                            .Id_Producto = IntOf(rd, cs, "Id_Producto"), .N_Producto = SOf(rd, cs, "N_Producto"),
                            .Origen = SOf(rd, cs, "Origen"), .Presentacion = SOf(rd, cs, "Presentacion"),
                            .Tipo = SOf(rd, cs, "Tipo"), .Marca = SOf(rd, cs, "Marca"),
                            .Caracteristicas = SOf(rd, cs, "Caracteristicas"),
                            .ImagenCH = BytesOf(rd, cs, "ImagenCH"), .ImagenGR = BytesOf(rd, cs, "ImagenGR")}
                    End If
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    ''' <summary>op=1 — upsert de PRODUCTOS_APP (imagen + características).</summary>
    Public Function GuardarProductoApp(p As ProductoApp) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosImg", 1)
                c.Parameters.AddWithValue("@Id_Producto", p.Id_Producto)
                c.Parameters.AddWithValue("@N_Producto", If(p.N_Producto, ""))
                c.Parameters.AddWithValue("@Origen", If(p.Origen, ""))
                c.Parameters.AddWithValue("@Presentacion", If(p.Presentacion, ""))
                c.Parameters.AddWithValue("@Tipo", If(p.Tipo, ""))
                c.Parameters.AddWithValue("@Marca", If(p.Marca, ""))
                c.Parameters.AddWithValue("@Caracteristicas", If(p.Caracteristicas, ""))
                c.Parameters.Add("@ImagenCH", SqlDbType.VarBinary).Value = If(p.ImagenCH Is Nothing, CObj(DBNull.Value), p.ImagenCH)
                c.Parameters.Add("@ImagenGR", SqlDbType.VarBinary).Value = If(p.ImagenGR Is Nothing, CObj(DBNull.Value), p.ImagenGR)
                Return Convert.ToInt32(c.ExecuteScalar()) >= 0
            End Using
        End Using
    End Function

    ' ── PRECIOS POR CLIENTE / pestaña Clientes (dbo.sp_ProductosCli @operacion) ──
    ''' <summary>op=0 — precios de todos los clientes para el producto.</summary>
    Public Function ListarPreciosCliente(idProducto As Integer) As List(Of PrecioClienteProd)
        Dim l As New List(Of PrecioClienteProd)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosCli", 0)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                Using rd = c.ExecuteReader()
                    Dim cs = Cols(rd)
                    While rd.Read()
                        l.Add(New PrecioClienteProd With {
                            .Id_Cliente = IntOf(rd, cs, "Id_Cliente"), .N_Cliente = SOf(rd, cs, "N_Cliente"),
                            .Cve_Cliente = SOf(rd, cs, "Cve_Cliente"), .Precio_Lista = DecOf(rd, cs, "Precio_Lista"),
                            .Und_Venta = SOf(rd, cs, "Und_Venta"), .Plazo_Rep = IntOf(rd, cs, "Plazo_Rep"),
                            .Fh_Actualizacion = DateOf(rd, cs, "Fh_Actualizacion", New Date(1900, 1, 1)),
                            .Descuento = DecOf(rd, cs, "Descuento"), .ProdDesc = BoolOf(rd, cs, "ProdDesc"),
                            .Fh_Vencimiento = DateOf(rd, cs, "Fh_Vencimiento", Date.Today),
                            .Unidad_Venta = IntOf(rd, cs, "Unidad_Venta")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    ''' <summary>op=1 — actualiza el precio de lista de un cliente (modificación masiva por fila).</summary>
    Public Function ActualizarPrecioCliente(idProducto As Integer, idCliente As Integer, precio As Decimal) As Integer
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosCli", 1)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                c.Parameters.Add("@Id_Cliente", SqlDbType.Int).Value = idCliente
                c.Parameters.Add("@Precio_Lista", SqlDbType.Money).Value = precio
                Return Convert.ToInt32(c.ExecuteScalar())
            End Using
        End Using
    End Function

    ''' <summary>op=2 — actualiza el descuento de un cliente.</summary>
    Public Function ActualizarDescuentoCliente(idProducto As Integer, idCliente As Integer, prodDesc As Boolean, descuento As Decimal, fhVencimiento As Date) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosCli", 2)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                c.Parameters.Add("@Id_Cliente", SqlDbType.Int).Value = idCliente
                c.Parameters.Add("@ProdDesc", SqlDbType.Bit).Value = prodDesc
                c.Parameters.Add("@Descuento", SqlDbType.Decimal).Value = descuento
                c.Parameters.Add("@Fh_Vencimiento", SqlDbType.DateTime).Value = fhVencimiento
                Return Convert.ToInt32(c.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    ''' <summary>op=3 — borra el renglón de un cliente para el producto.</summary>
    Public Function BorrarPrecioCliente(idProducto As Integer, idCliente As Integer) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosCli", 3)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                c.Parameters.Add("@Id_Cliente", SqlDbType.Int).Value = idCliente
                Return Convert.ToInt32(c.ExecuteScalar()) > 0
            End Using
        End Using
    End Function

    ''' <summary>op=4 — inserta el cliente en PROD_CLIENTE con el precio de venta del producto.</summary>
    Public Function InsertarPrecioCliente(idProducto As Integer, idCliente As Integer) As Boolean
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosCli", 4)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                c.Parameters.Add("@Id_Cliente", SqlDbType.Int).Value = idCliente
                Return Convert.ToInt32(c.ExecuteScalar()) = 1
            End Using
        End Using
    End Function

    ''' <summary>op=5 — clientes que NO están en PROD_CLIENTE para el producto (búsqueda server-side).</summary>
    Public Function ClientesDisponibles(idProducto As Integer, Optional q As String = Nothing, Optional limit As Integer = 50) As List(Of ClienteLista)
        Dim l As New List(Of ClienteLista)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosCli", 5)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                c.Parameters.Add("@q", SqlDbType.VarChar, 200).Value = If(String.IsNullOrWhiteSpace(q), CObj(DBNull.Value), q.Trim())
                c.Parameters.Add("@limit", SqlDbType.Int).Value = limit
                Using rd = c.ExecuteReader()
                    Dim cs = Cols(rd)
                    While rd.Read()
                        l.Add(New ClienteLista With {.Id_Cliente = IntOf(rd, cs, "Id_Cliente"), .N_Cliente = SOf(rd, cs, "N_Cliente"), .RFC = SOf(rd, cs, "RFC")})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

    ' ── PRECIOS POR PROVEEDOR / pestaña Proveedores (dbo.sp_ProductosPro @operacion) ──
    ''' <summary>op=0 — precios de todos los proveedores para el producto (solo lectura).</summary>
    Public Function ListarPreciosProveedor(idProducto As Integer) As List(Of PrecioProveedorProd)
        Dim l As New List(Of PrecioProveedorProd)
        Using con = NuevaConexion()
            con.Open()
            Using c = CmdSp(con, "sp_ProductosPro", 0)
                c.Parameters.Add("@Id_Producto", SqlDbType.Int).Value = idProducto
                Using rd = c.ExecuteReader()
                    Dim cs = Cols(rd)
                    While rd.Read()
                        l.Add(New PrecioProveedorProd With {
                            .Id_Proveedor = IntOf(rd, cs, "Id_Proveedor"), .N_Proveedor = SOf(rd, cs, "N_Proveedor"),
                            .Cve_Proveedor = SOf(rd, cs, "Cve_Proveedor"), .Precio_Lista = DecOf(rd, cs, "Precio_Lista"),
                            .Und_Venta = SOf(rd, cs, "Und_Venta"), .Plazo_Rep = IntOf(rd, cs, "Plazo_Rep"),
                            .Fh_Actualizacion = DateOf(rd, cs, "Fh_Actualizacion", New Date(1900, 1, 1))})
                    End While
                End Using
            End Using
        End Using
        Return l
    End Function

End Module
