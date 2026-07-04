# Instalador — Gouda 2026 WF

Genera `Gouda2026WF-Setup.msi`, un instalador de Windows **autónomo** (self-contained):
no requiere tener .NET instalado en la máquina destino.

## Qué hace el instalador
- Instala la aplicación en `C:\Program Files\Gouda2026WF`.
- Crea accesos directos en el **Menú Inicio** y en el **Escritorio**.
- Aparece en **Agregar o quitar programas** (permite desinstalar).
- Soporta actualización mayor: instalar una versión nueva reemplaza la anterior.

## Regenerar el instalador
Requisitos: .NET 8 SDK y WiX 5.

```powershell
dotnet tool install --global wix --version 5.0.2   # una sola vez
powershell -ExecutionPolicy Bypass -File build-installer.ps1
```

O manualmente:
```powershell
dotnet publish ..\Gouda2026WF\Gouda2026WF.vbproj -c Release -r win-x64 --self-contained true -o .\publish
wix build Gouda2026WF.wxs -d PublishDir=.\publish -o Gouda2026WF-Setup.msi
```

## Instalar / desinstalar
```powershell
msiexec /i Gouda2026WF-Setup.msi          # instalar (UI)
msiexec /i Gouda2026WF-Setup.msi /qn      # instalar silencioso
msiexec /x Gouda2026WF-Setup.msi          # desinstalar
```

## Nota sobre el tamaño (~97 MB)
El peso proviene de la suite **Telerik UI** referenciada en el proyecto
(`UI.for.WinForms.AllControls.Net80`, que arrastra ensamblados de WinForms, WPF y
Document Processing). El código actual usa **WinForms estándar** y no consume Telerik.
Si se quita esa referencia del `.vbproj`, el publish baja de ~267 MB a ~70 MB
(solo runtime .NET) y el MSI a ~30 MB. Se dejó la referencia intacta porque venía
en el scaffold original; quitarla es una decisión a confirmar.
