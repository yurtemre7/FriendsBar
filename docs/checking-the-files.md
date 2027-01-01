# Checking the files

The mod is built on the author's side and not by GitHub, because building it needs PEAK's own files. You don't have to take our word for what is in it. These checks go from quick to thorough:

| Check | What it shows | What you need |
| --- | --- | --- |
| [Virus scan](#virus-scan) | Antivirus programs don't recognise anything bad. It doesn't prove that a file is safe | A browser |
| [Compare with GitHub](#compare-with-github) | Your file is the published one, and nobody changed it on the way to you | Windows |
| [Rebuild from the source](#rebuild-from-the-source) | The code in your file is the public code in this repository | PEAK and the .NET SDK |

None of them reads the code for you. The [source](../src/FriendsBar) is there for that, and a free tool such as [ILSpy](https://github.com/icsharpcode/ILSpy) shows the code inside the `.dll` itself.

## Virus scan

The `.dll` of version 0.8.2 was found clean by all 69 scanners in [its VirusTotal report](https://www.virustotal.com/gui/file/d541f2ec3e768adf2f0df0cf469ac914a5314d3a44ddfb9bff4d4bc1da31bc3b) on 31 December 2026. For another version, upload `yurtemre7.FriendsBar.dll` to [VirusTotal](https://www.virustotal.com/) yourself, or use the link that the script below prints. That link only works if someone has uploaded the same file before.

## Compare with GitHub

1. Download [`verify.ps1`](https://raw.githubusercontent.com/yurtemre7/FriendsBar/main/tools/verify.ps1) (right-click, **Save link as**). It is a text file, so you can read it first.
2. Open PowerShell in the folder with the script and run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File verify.ps1
   ```

It checks the mod in PEAK's default Steam folder. For a file somewhere else, such as a download or a mod manager's profile, add `-File` and the path of the `.dll` or the zip:

```powershell
powershell -ExecutionPolicy Bypass -File verify.ps1 -File "$HOME\Downloads\FriendsBar-manual-install.zip"
```

The script compares the SHA-256 of the `.dll`, because the zips on the three sites are packed differently and only the `.dll` inside is the same. It works for version 0.2.0 and newer. Without the script, run `Get-FileHash yurtemre7.FriendsBar.dll` on your file and on the one from [GitHub Releases](https://github.com/yurtemre7/FriendsBar/releases), and compare the two.

## Rebuild from the source

This needs PEAK and the [.NET SDK](https://dotnet.microsoft.com/en-us/download) 10 or newer. Add `-Rebuild`:

```powershell
powershell -ExecutionPolicy Bypass -File verify.ps1 -Rebuild
```

If PEAK isn't in the default Steam folder, also add `-PeakFolder` and the folder with `PEAK.exe`. The script downloads the source of your version, builds it in a temporary folder and compares all the code in both files. Your game folder is only read.

- **Up to version 0.8.1, the SHA-256 of your own build will be different**, even though the code is the same. Those files also hold debug data, which isn't code and comes out differently on each computer. The script therefore compares the code, texts and built-in data, and leaves out the debug data and the file's header. Newer versions have no debug data, so your build should be exactly the published file.
- **After a PEAK update**, an older version may not build anymore, or may build differently. That alone doesn't mean that something is wrong with the file.

If the script gives a warning for a file from one of the three sites, please [open an issue](https://github.com/yurtemre7/FriendsBar/issues) with its output.
