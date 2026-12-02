# QuickLook.Plugin.PrivacyMode

A separate QuickLook privacy-mode plugin. It replaces the approach of masking `.env` values inside TextViewer ([QuickLook#2070](https://github.com/QL-Win/QuickLook/pull/2070)).

Its priority is higher than TextViewer. For an environment file, the preview shows only a privacy notice icon, a short explanation, and a button labeled "Turn off privacy mode". The plugin does not read the file. After the button is clicked, the current file is handed to TextViewer. The next preview of an environment file starts in privacy mode again.

## File names

Matching uses the file name only. The file contents are not read. A directory is left alone even when its name matches.

Patterns come from `FileNames` in the plugin settings. `*` matches any text, including none, and matching ignores case. Separate patterns with `;`, `,`, or a new line. The value replaces the built-in list.

When `FileNames` is missing, these patterns are used:

- `.env`
- `.env.*` (`.env.local`, `.env.production`, `.env.example`, and so on)
- `.envrc`
- `*.env` (`production.env`, and so on)

An empty `FileNames` matches nothing. Restart QuickLook after editing the file:

`%APPDATA%\pooi.moe\QuickLook\QuickLook.Plugin.PrivacyMode.config`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Settings>
  <FileNames>.env;.env.*;.envrc;*.env;*.pem;id_rsa</FileNames>
</Settings>
```

A portable QuickLook keeps this file under `UserData\` next to the program.

## Priority

`Priority` is `1`. TextViewer is `-5` and accepts every text file. `1` is also above the usual `0`, so environment files reach this plugin first. A plugin that deliberately uses a higher priority can still take the file.

## After turning it off

The button calls `PluginHelper.InvokePluginPreview("QuickLook.Plugin.TextViewer", path)`. The host switches straight to TextViewer and does not call `CanHandle` again.

That applies to the current preview only. Closing the window, or moving to another file and back, turns privacy mode on again. Looking at one file during a screen share does not leave later environment files visible.

To leave the plugin off, set `Enabled` to `False` and restart QuickLook:

`%APPDATA%\pooi.moe\QuickLook\QuickLook.Plugin.PrivacyMode.config`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Settings>
  <Enabled>False</Enabled>
</Settings>
```

The first preview creates an empty `Settings` file when none exists. With the plugin disabled, matched files go straight to TextViewer and their contents are shown.

## Build and install

```powershell
dotnet test
.\Scripts\pack-zip.ps1
```

The script builds Release and writes `QuickLook.Plugin.PrivacyMode.qlplugin` at the repository root. The package contains the plugin DLL, `Translations.config`, and `QuickLook.Plugin.Metadata.config`. It does not contain `QuickLook.Common.dll`. Install it with QuickLook's plugin installer.

To install by hand, copy the DLL and `Translations.config` to:

`%APPDATA%\pooi.moe\QuickLook\QuickLook.Plugin\QuickLook.Plugin.PrivacyMode\`

Then restart QuickLook.

## License

[BSD Zero Clause License](LICENSE) (0BSD).
