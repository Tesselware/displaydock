<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# DisplayDock
[Product page](https://tesselware.github.io/site/apps/displaydock/) · [Latest release](https://github.com/Tesselware/displaydock/releases/latest) · [Actions](https://github.com/Tesselware/displaydock/actions)


DisplayDock это менеджер профилей мониторов и док-станций от Tesselware Labs. Версия 0.2.0 показывает текущую конфигурацию, сохраняет профили и применяет их через preview с backup и undo.

## Стек

- C# и .NET 8
- WPF с Fluent-подобными ресурсами Windows 11
- `System.Windows.Forms.Screen` для read-only discovery мониторов
- JSON в `%LOCALAPPDATA%/Tesselware Labs/DisplayDock`
- xUnit для тестов

WinUI 3 не установлен в текущей среде, поэтому 0.2.0 использует WPF. Доменный слой не зависит от WPF и может быть перенесен на WinUI 3 позже.

## Запуск

Требуется Windows 11 и .NET 8 SDK.

```powershell
dotnet restore DisplayDock.slnx
dotnet run --project src/DisplayDock.App/DisplayDock.App.csproj
```

Для проверки:

```powershell
dotnet build DisplayDock.slnx --configuration Release
dotnet test DisplayDock.slnx --configuration Release
```

Для portable-релиза:

```powershell
.\scripts\package.ps1
.\scripts\build-installer.ps1 -SkipPackage
```

Portable ZIP появится в `release/Tesselware-DisplayDock-0.2.0-win-x64.zip`. Если Inno Setup не установлен, `build-installer.ps1` оставит исходник `installer/DisplayDock.iss` и завершится с предупреждением.

## Документация

- [Архитектура](docs/architecture.md)
- [UX и UI](docs/ux-ui.md)
- [Модель угроз](docs/threat-model.md)
- [Roadmap](roadmap.md)
- [Visual QA](docs/visual-qa.md)
- [Release notes 0.2.0](docs/release-notes-0.2.0.md)
- [Исходный план](docs/architecture-and-ui-plan.md)

## Безопасность 0.2.0

Приложение читает список мониторов и локальные JSON-файлы. Применение профиля запускается только из preview, сохраняет backup и доступно для undo. Elevation не требуется.

## Лицензия и приватность

Проект распространяется по [MIT License](LICENSE). Детали локального хранения описаны в [PRIVACY.md](PRIVACY.md).



