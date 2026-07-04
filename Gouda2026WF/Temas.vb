Imports Telerik.WinControls
Imports Telerik.WinControls.Themes

''' <summary>
''' Registro y aplicación de temas Telerik. Los temas deben instanciarse
''' una vez para quedar registrados y poder aplicarse por nombre.
''' </summary>
Public Module Temas

    Private _reg As Boolean = False
    Public ReadOnly Disponibles As New List(Of String)

    ''' <summary>Registra el conjunto de temas y llena Disponibles con sus nombres.</summary>
    Public Sub Registrar()
        If _reg Then Return
        Agregar(New FluentTheme())
        Agregar(New FluentDarkTheme())
        Agregar(New Windows11Theme())
        Agregar(New MaterialTheme())
        Agregar(New Office2019LightTheme())
        Agregar(New VisualStudio2022LightTheme())
        Agregar(New DesertTheme())
        Agregar(New CrystalTheme())
        _reg = True
    End Sub

    Private Sub Agregar(t As RadThemeComponentBase)
        If Not Disponibles.Contains(t.ThemeName) Then Disponibles.Add(t.ThemeName)
    End Sub

    Public Sub Aplicar(nombre As String)
        If Not String.IsNullOrEmpty(nombre) Then ThemeResolutionService.ApplicationThemeName = nombre
    End Sub

    Public Function Actual() As String
        Return ThemeResolutionService.ApplicationThemeName
    End Function

End Module
