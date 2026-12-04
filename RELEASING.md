# Releasing

1. Set `AppInfo.Version` in `src/Common/AppInfo.cs` and add a dated section for that version to [CHANGELOG.md](CHANGELOG.md).
2. Run `.\build.ps1 -Test`. On a clean Windows account, try the example, adding and running a script and a project command, both tray click modes and the installer. Try an upgrade and check that it keeps your saved entries.
3. Commit the release changes, then tag and push. Use the same version for the tag and the exe.

   ```powershell
   git push origin main
   git tag v2.0.0
   git push origin v2.0.0
   ```

4. The [release workflow](.github/workflows/release.yml) checks the tag, runs the tests and publishes the installer, portable exe, portable zip and `SHA256SUMS.txt` to [GitHub Releases](https://github.com/thanaphatpanmas/script-tray/releases). Verify the four assets before sharing the release.

If a tag push does not start a release run, open **Actions → Release → Run workflow** on the main branch and enter the existing tag.

To build the installer locally, build the exe first, then run Inno Setup 6 from PowerShell. The installer version comes from the exe.

```powershell
.\build.ps1
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" installer\ScriptTray.iss
```

The output is in `dist\`. The installer and portable exe are unsigned. **Check for Updates** in the app finds the latest release when the repository is publicly accessible. An in-app upgrade checks the installer's SHA-256 before starting Setup.
