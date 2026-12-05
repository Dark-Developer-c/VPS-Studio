# DewVPS Studio

A Windows desktop workspace for SSH server administration, remote file management, code editing and interactive shell access.

## Terminal input fix

The terminal command editor reuses Avalonia's standard `TextBox` style key so its input template is rendered correctly. Enter sends the current command or script, Ctrl+Enter inserts a newline, and the Run button executes the same command path.

## Build

```powershell
dotnet restore .\VPSStudio.sln
dotnet build .\VPSStudio.sln -c Release
dotnet run --project .\src\VPSStudio\VPSStudio.csproj
```
