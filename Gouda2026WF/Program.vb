Friend Module Program

    <STAThread()>
    Friend Sub Main(args As String())
        Application.SetHighDpiMode(HighDpiMode.SystemAware)
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(False)

        ' Temas Telerik: registra el set, carga el tema guardado (default Crystal) y lo aplica.
        Temas.Registrar()
        Config.Cargar()
        Dim temaInicial = Config.Datos.Tema
        If Not Temas.Disponibles.Contains(temaInicial) Then temaInicial = "Crystal"
        Telerik.WinControls.ThemeResolutionService.ApplicationThemeName = temaInicial

        Do
            ' 1) Pantalla de acceso. Si no se autentica, se cierra la app.
            Using login As New frmLogin()
                If login.ShowDialog() <> DialogResult.OK Then Return
            End Using

            ' 2) Pantalla principal con la sesión iniciada.
            Dim principal As New frmPrincipal()
            Application.Run(principal)

            ' Si el usuario cerró sesión, se repite el ciclo (vuelve al login).
            If Not principal.ReLogin Then Return
        Loop

    End Sub

End Module
