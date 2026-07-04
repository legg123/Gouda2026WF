Imports System.Drawing.Drawing2D
Imports Telerik.WinControls.UI

''' <summary>
''' Barra lateral de navegación con RadTreeView (Telerik): jerarquía de
''' módulos con iconos, temati­zada con Fluent. Notifica con NavSelected.
''' </summary>
Public Class ucSidebar
    Inherits UserControl

    Public Event NavSelected(route As String, titulo As String)

    Private ReadOnly Navy As Color = Color.FromArgb(30, 58, 95)
    Private ReadOnly SidebarTop As Color = Color.FromArgb(22, 45, 74)
    Private ReadOnly Gold As Color = Color.FromArgb(255, 215, 0)

    Private tree As RadTreeView
    Private _suppress As Boolean = False
    Private ReadOnly _nodoPorRuta As New Dictionary(Of String, RadTreeNode)

    Public Sub New()
        DoubleBuffered = True
        Width = 248
        BackColor = SidebarTop

        Dim header As New Panel With {.Dock = DockStyle.Top, .Height = 56, .BackColor = SidebarTop}
        AddHandler header.Paint, AddressOf Header_Paint

        tree = New RadTreeView With {.Dock = DockStyle.Fill, .ShowLines = False, .FullRowSelect = True}
        tree.AllowDragDrop = False
        tree.ItemHeight = 30
        AddHandler tree.SelectedNodeChanged, AddressOf Tree_SelectedNodeChanged

        Controls.Add(tree)
        Controls.Add(header)

        Construir()
    End Sub

    Private Sub Construir()
        tree.Nodes.Add(Leaf("Dashboard", "home", "/dashboard", "Dashboard"))

        Dim gMant = Grupo("Mantenimiento", "settings")

        Dim gCat = Grupo("Catálogos", "tag")
        gCat.Nodes.Add(Leaf("Familias", "dot", "/catalogos/familias", "Familias de Productos"))
        gCat.Nodes.Add(Leaf("Unidades", "dot", "/catalogos/unidades", "Unidades de Medida"))
        gCat.Nodes.Add(Leaf("Productos", "dot", "/catalogos/productos", "Catálogo de Productos"))
        gMant.Nodes.Add(gCat)

        Dim gCli = Grupo("Clientes", "people")
        gCli.Nodes.Add(Leaf("Datos de Clientes", "dot", "/clientes/datos", "Datos de Clientes"))
        gCli.Nodes.Add(Leaf("Direcciones", "dot", "/clientes/direcciones", "Direcciones de Cliente"))
        gCli.Nodes.Add(Leaf("Agentes de Venta", "dot", "/clientes/agentes", "Agentes de Venta"))
        gCli.Nodes.Add(Leaf("Giros Clientes", "dot", "/clientes/giros", "Giros de Clientes"))
        gMant.Nodes.Add(gCli)

        Dim gInvC = Grupo("Inventarios (Cat.)", "box")
        gInvC.Nodes.Add(Leaf("Almacenes", "dot", "/inventarios/almacenes", "Catálogo de Almacenes"))
        gInvC.Nodes.Add(Leaf("Ubicaciones", "dot", "/inventarios/ubicaciones", "Catálogo de Ubicaciones"))
        gMant.Nodes.Add(gInvC)

        Dim gProv = Grupo("Proveedores", "building")
        gProv.Nodes.Add(Leaf("Datos de Proveedores", "dot", "/proveedores/datos", "Datos de Proveedores"))
        gMant.Nodes.Add(gProv)

        Dim gGen = Grupo("Generales", "folder")
        gGen.Nodes.Add(Leaf("Catálogos CFDI", "dot", "/catalogos/cfdi", "Catálogos CFDI"))
        gGen.Nodes.Add(Leaf("Claves CFDI", "dot", "/catalogos/claves-cfdi", "Claves CFDI"))
        gGen.Nodes.Add(Leaf("Relación CFDI-Gouda", "dot", "/catalogos/relacion-cfdi", "Relación CFDI-Gouda"))
        gGen.Nodes.Add(Leaf("Tabla de IVA", "dot", "/catalogos/tabla-iva", "Tabla de IVA"))
        gGen.Nodes.Add(Leaf("Tablas IEPS", "dot", "/catalogos/tabla-ieps", "Tablas IEPS"))
        gGen.Nodes.Add(Leaf("Países", "dot", "/catalogos/paises", "Países"))
        gGen.Nodes.Add(Leaf("Estados", "dot", "/catalogos/estados", "Estados"))
        gGen.Nodes.Add(Leaf("Ciudades", "dot", "/catalogos/ciudades", "Ciudades"))
        gMant.Nodes.Add(gGen)

        tree.Nodes.Add(gMant)
        gMant.Expanded = True

        Dim gVen = Grupo("Ventas", "cart")
        gVen.Nodes.Add(Leaf("Pedidos", "dot", "/ventas/pedidos", "Pedidos de Venta"))
        gVen.Nodes.Add(Leaf("Facturas", "dot", "/ventas/facturas", "Facturas de Venta"))
        gVen.Nodes.Add(Leaf("Entregas", "dot", "/ventas/entregas", "Entregas"))
        gVen.Nodes.Add(Soon("Cobros"))
        gVen.Nodes.Add(Soon("Cartera Clientes"))
        gVen.Nodes.Add(Soon("Notas Crédito"))
        tree.Nodes.Add(gVen)

        Dim gCom = Grupo("Compras", "truck")
        gCom.Nodes.Add(Leaf("Órdenes de Compra", "dot", "/compras/ordenes", "Órdenes de Compra"))
        gCom.Nodes.Add(Leaf("Recepción", "dot", "/compras/recepciones", "Recepción de Compras"))
        gCom.Nodes.Add(Leaf("Facturas Proveedores", "dot", "/compras/facturas-proveedores", "Facturas Proveedores"))
        gCom.Nodes.Add(Leaf("Cuentas por Pagar", "dot", "/compras/cuentas-por-pagar", "Cuentas por Pagar"))
        gCom.Nodes.Add(Leaf("Pagos Proveedores", "dot", "/compras/pagos-proveedores", "Pagos Proveedores"))
        tree.Nodes.Add(gCom)

        Dim gInv = Grupo("Inventarios", "swap")
        gInv.Nodes.Add(Leaf("Traspasos", "dot", "/inventarios/traspasos", "Traspasos de Inventario"))
        gInv.Nodes.Add(Leaf("Kardex", "dot", "/inventarios/kardex", "Kardex de Inventario"))
        gInv.Nodes.Add(Soon("Existencias"))
        gInv.Nodes.Add(Soon("Conteo Físico"))
        tree.Nodes.Add(gInv)

        Dim gAdm = Grupo("Administración", "settings")
        gAdm.Nodes.Add(Leaf("Usuarios", "people", "/admin/usuarios", "Usuarios del Sistema"))
        gAdm.Nodes.Add(Leaf("Configuración", "settings", "/admin/configuracion", "Configuración de la Empresa"))
        gAdm.Nodes.Add(Leaf("Auditoría", "file", "/admin/auditoria", "Auditoría de Autorizaciones"))
        gAdm.Nodes.Add(Leaf("Apariencia", "palette", "/admin/apariencia", "Apariencia"))
        tree.Nodes.Add(gAdm)
    End Sub

    ' ── Builders ─────────────────────────────────────────────────────
    Private Function Grupo(texto As String, icono As String) As RadTreeNode
        Return New RadTreeNode(texto) With {.Image = IconoBmp(icono, Navy, 18)}
    End Function

    Private Function Leaf(texto As String, icono As String, ruta As String, titulo As String) As RadTreeNode
        Dim n As New RadTreeNode(texto) With {.Image = IconoBmp(icono, Color.FromArgb(90, 110, 140), 14)}
        n.Tag = New String() {ruta, titulo}
        _nodoPorRuta(ruta) = n
        Return n
    End Function

    Private Function Soon(texto As String) As RadTreeNode
        Return New RadTreeNode(texto & "   (Pronto)") With {.Image = IconoBmp("dot", Color.Silver, 14), .Enabled = False}
    End Function

    Private Function IconoBmp(nombre As String, color As Color, tam As Integer) As Bitmap
        Dim bmp As New Bitmap(tam, tam)
        Using g = Graphics.FromImage(bmp)
            g.SmoothingMode = SmoothingMode.AntiAlias
            Iconos.Dibujar(g, nombre, New Point(tam \ 2, tam \ 2), color, 1.5F)
        End Using
        Return bmp
    End Function

    ' ── Interacción ──────────────────────────────────────────────────
    Private Sub Tree_SelectedNodeChanged(sender As Object, e As RadTreeViewEventArgs)
        If _suppress Then Return
        Dim node = e.Node
        If node Is Nothing Then Return
        Dim tag = TryCast(node.Tag, String())
        If tag IsNot Nothing Then
            RaiseEvent NavSelected(tag(0), tag(1))
        Else
            node.Expanded = Not node.Expanded
        End If
    End Sub

    ''' <summary>Selecciona y expande el nodo de la ruta indicada (sin re-navegar).</summary>
    Public Sub SetActive(route As String)
        Dim n As RadTreeNode = Nothing
        If _nodoPorRuta.TryGetValue(route, n) AndAlso n IsNot Nothing Then
            _suppress = True
            Dim p = n.Parent
            While p IsNot Nothing
                p.Expanded = True
                p = p.Parent
            End While
            tree.SelectedNode = n
            _suppress = False
        End If
    End Sub

    Public Sub ToggleCollapse()
        ' RadTreeView no usa riel colapsable; método conservado por compatibilidad.
    End Sub

    Private Sub Header_Paint(sender As Object, e As PaintEventArgs)
        Dim g = e.Graphics
        g.SmoothingMode = SmoothingMode.AntiAlias
        Using b As New SolidBrush(Gold) : g.FillRectangle(b, 16, 19, 18, 18) : End Using
        Using b As New SolidBrush(SidebarTop) : g.FillRectangle(b, 21, 24, 8, 8) : End Using
        Using f As New Font("Segoe UI", 14.0F, FontStyle.Bold)
            Dim wg = TextRenderer.MeasureText(g, "Gouda ", f, Size.Empty, TextFormatFlags.NoPadding).Width
            TextRenderer.DrawText(g, "Gouda ", f, New Point(42, 16), Color.White, TextFormatFlags.NoPadding)
            TextRenderer.DrawText(g, "Web", f, New Point(42 + wg, 16), Gold, TextFormatFlags.NoPadding)
        End Using
    End Sub

End Class
