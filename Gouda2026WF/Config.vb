Imports System.IO
Imports System.Text.Json

''' <summary>Preferencias persistentes de la aplicación (primera variable: Tema).</summary>
Public Class AppConfig
    Public Property Tema As String = "Crystal"
    ''' <summary>Si está activo, los campos de texto alfanumérico se escriben en MAYÚSCULAS.</summary>
    Public Property Mayusculas As Boolean = True
End Class

''' <summary>
''' Carga/guarda las preferencias en %AppData%\Gouda2026WF\config.json.
''' </summary>
Public Module Config
    Private ReadOnly Carpeta As String =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Gouda2026WF")
    Private ReadOnly Archivo As String = Path.Combine(Carpeta, "config.json")

    Public Datos As AppConfig = New AppConfig()

    Public Sub Cargar()
        Try
            If File.Exists(Archivo) Then
                Dim c = JsonSerializer.Deserialize(Of AppConfig)(File.ReadAllText(Archivo))
                If c IsNot Nothing Then Datos = c
            End If
        Catch
            Datos = New AppConfig()
        End Try
        If String.IsNullOrWhiteSpace(Datos.Tema) Then Datos.Tema = "Crystal"
    End Sub

    Public Sub Guardar()
        Try
            Directory.CreateDirectory(Carpeta)
            File.WriteAllText(Archivo, JsonSerializer.Serialize(Datos, New JsonSerializerOptions With {.WriteIndented = True}))
        Catch
        End Try
    End Sub
End Module
