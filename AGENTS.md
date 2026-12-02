# QuickLook.Plugin.PrivacyMode

## Package after every change

If this session changes any file in the repository, build the plugin package before finishing. Do not ask first.

From the repository root:

```powershell
.\Scripts\pack-zip.ps1
```

The script builds Release and writes `QuickLook.Plugin.PrivacyMode.qlplugin` at the repository root. The package contains the plugin DLL, `Translations.config`, and `QuickLook.Plugin.Metadata.config`. Do not invent another packaging step, and do not include `QuickLook.Common.dll`.

- If the build or the package step fails, fix it and run the script again. Do not finish on a failed package.
- `*.qlplugin` is listed in `.gitignore`. Do not commit that file unless the user explicitly asks.
- Skip packaging when no file was changed.
