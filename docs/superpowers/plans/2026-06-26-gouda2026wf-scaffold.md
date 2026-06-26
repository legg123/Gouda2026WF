# Gouda2026WF Scaffold Implementation Plan

> **For agentic workers:** This is a scaffolding plan (project generation + rename),
> not a TDD feature plan. Verification is `dotnet build`, not unit tests.

**Goal:** Create a new VS-2026-compatible Visual Studio solution `Gouda2026WF` with a single
VB.NET WinForms project targeting `net8.0`, whose startup form is `frmPrincipal`.

**Architecture:** Use the .NET CLI (`dotnet new`) to generate an SDK-style solution and a
VB WinForms project, pin the SDK to 8.0.x via `global.json` for reproducible `net8.0`
targeting, then rename the default `Form1` to `frmPrincipal` and update the application
startup-form wiring.

**Tech Stack:** .NET 8 SDK (8.0.422), VB.NET, Windows Forms, MSBuild SDK-style projects.

## Global Constraints

- Language: VB.NET (`-lang VB`)
- Project type: Windows Forms (`winforms` template)
- Target framework: `net8.0-windows` (the WinForms template appends `-windows`; this IS net8.0 LTS)
- Location: `C:\PROYECTO_QIVS`
- Solution name: `Gouda2026WF`
- Project name: `Gouda2026WF`
- Main form: `frmPrincipal` (rename of default `Form1`, set as startup form)

---

### Task 1: Pin SDK and generate solution + project

**Files:**
- Create: `C:\PROYECTO_QIVS\global.json`
- Create: `C:\PROYECTO_QIVS\Gouda2026WF.sln`
- Create: `C:\PROYECTO_QIVS\Gouda2026WF\Gouda2026WF.vbproj` (+ default Form1 files, My Project)

- [ ] **Step 1:** Write `global.json` pinning the .NET 8 SDK with `rollForward: latestFeature`.
- [ ] **Step 2:** `dotnet new sln -n Gouda2026WF -o C:\PROYECTO_QIVS`
- [ ] **Step 3:** `dotnet new winforms -lang VB -n Gouda2026WF -o C:\PROYECTO_QIVS\Gouda2026WF`
- [ ] **Step 4:** `dotnet sln C:\PROYECTO_QIVS\Gouda2026WF.sln add C:\PROYECTO_QIVS\Gouda2026WF\Gouda2026WF.vbproj`
- [ ] **Step 5:** Inspect generated files to confirm `TargetFramework`, default form filenames, and startup wiring (`My Project\Application.myapp`, `Application.Designer.vb`).

### Task 2: Rename Form1 → frmPrincipal and rewire startup

**Files:**
- Rename: `Form1.vb` → `frmPrincipal.vb` (class `Form1` → `frmPrincipal`)
- Rename: `Form1.Designer.vb` → `frmPrincipal.Designer.vb` (partial class + `Me.Text`)
- Modify: `My Project\Application.myapp` (`<MainForm>Form1</MainForm>` → `frmPrincipal`)
- Modify: `My Project\Application.Designer.vb` (`Me.MainForm = ...Form1` → `frmPrincipal`)

- [ ] **Step 1:** Rename both form files on disk.
- [ ] **Step 2:** Replace `Class Form1` → `Class frmPrincipal` in both partial-class files; update default `Text`.
- [ ] **Step 3:** Update startup-form references so the app launches `frmPrincipal`.

### Task 3: Verify the build (verification-before-completion)

- [ ] **Step 1:** `dotnet build C:\PROYECTO_QIVS\Gouda2026WF.sln -c Debug`
- [ ] **Step 2:** Confirm output: `Build succeeded`, 0 Errors, target `net8.0-windows`. Show result to user.
