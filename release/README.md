# Release artifacts

DisplayDock 0.2.0 публикуется для Windows 11 x64.

## Локальная сборка

```powershell
.\scripts\publish.ps1
.\scripts\package.ps1 -SkipPublish
.\scripts\build-installer.ps1 -SkipPackage
```

Результаты:

- `release/publish/win-x64` содержит publish output.
- `release/Tesselware-DisplayDock-0.2.0-win-x64.zip` содержит portable ZIP.
- `release/installer` содержит Inno Setup installer, если `ISCC.exe` установлен.
- При отсутствии Inno Setup скрипт создает `release/installer/Tesselware-DisplayDock-0.2.0-Setup.exe` через встроенный .NET bootstrapper.

Portable ZIP self-contained и не требует отдельной установки .NET Runtime. Для запуска нужен Windows 11 x64.

