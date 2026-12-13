# QuickLook.Plugin.PrivacyMode

A separate QuickLook privacy-mode plugin. It replaces the approach of masking `.env` values inside TextViewer ([QuickLook#2070](https://github.com/QL-Win/QuickLook/pull/2070)).

Its priority is higher than TextViewer. An environment file opens on a lock screen. QuickLook does not read the file there. **Try filtered preview** reads it and shows variable names and comments, with each value replaced by a fixed `********`, so the length of a value is not shown. A line above the text says whether values are hidden. Press **Reveal values** to see the original text. The next preview starts masked again, but only after the filtered preview has been chosen.

Check **Remember, and filter next time** before that button to skip the lock from then on. The choice is `ShowFiltered` in the plugin settings. Set it back to `False` to see the lock again. No restart is required.

```xml
<?xml version="1.0" encoding="utf-8"?>
<Settings>
  <ShowFiltered>False</ShowFiltered>
</Settings>
```

Lines that are not clearly safe (shell commands, `$(...)`, quoted multi-line values, heredocs, private key blocks) are hidden completely. Ordinary comments stay visible, so a secret written as plain text in a comment is shown. Files over 1 MB are not previewed.

## File names

Matching uses the file name only. A directory is left alone even when its name matches.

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

**Turn off privacy mode** walks the loaded plugins in priority order, skips this plugin, and calls `CanHandle` until one accepts the file. It then calls `PluginHelper.InvokePluginPreview` with that plugin's assembly name. The host opens the named plugin directly. A normal match would land here again, because this plugin's priority stays higher and `CanHandle` still returns true.

For the built-in names this is usually TextViewer. A pattern such as `*.png` or `*.html` goes to the image or HTML viewer when that plugin is installed and accepts the file. If no other plugin accepts it, the current screen stays up.

That applies to the current preview only. Closing the window, or moving to another file and back, returns to the lock, unless filtered preview was saved. Revealing values is never saved. Looking at one file during a screen share does not leave later environment files visible.

## Turning the plugin off

To leave the plugin off, set `Enabled` to `False` and restart QuickLook:

`%APPDATA%\pooi.moe\QuickLook\QuickLook.Plugin.PrivacyMode.config`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Settings>
  <Enabled>False</Enabled>
</Settings>
```

The first preview creates an empty `Settings` file when none exists. With the plugin disabled, matched files go straight to the viewer QuickLook would normally use.

## Build and install

```powershell
dotnet test
.\Scripts\pack-zip.ps1
```

The script builds Release and writes `QuickLook.Plugin.PrivacyMode.qlplugin` at the repository root. The package contains the plugin DLL, `Translations.config`, and `QuickLook.Plugin.Metadata.config`. It does not contain `QuickLook.Common.dll`. Install it with QuickLook's plugin installer.

To install by hand, copy the DLL, `Translations.config`, and `QuickLook.Plugin.Metadata.config` to:

`%APPDATA%\pooi.moe\QuickLook\QuickLook.Plugin\QuickLook.Plugin.PrivacyMode\`

Then restart QuickLook.

## License

[BSD Zero Clause License](LICENSE) (0BSD).
