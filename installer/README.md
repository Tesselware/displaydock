# Установщик DisplayDock

## Portable ZIP

Из корня проекта выполните:

```powershell
.\scripts\package.ps1
```

Архив появится в `release/Tesselware-DisplayDock-0.2.0-win-x64.zip`. По умолчанию публикация self-contained, поэтому .NET Runtime не требуется. Нужна Windows 11 x64.

## Installer EXE

Основной воспроизводимый bootstrapper собирается командой:

```powershell
.\scripts\build-installer.ps1
```

Если Inno Setup 6 установлен, скрипт использует `installer/DisplayDock.iss`. В текущей среде Inno Setup не найден, поэтому создается self-contained .NET bootstrapper `release/installer/Tesselware-DisplayDock-0.2.0-Setup.exe`. Установка выполняется в `%LOCALAPPDATA%/Programs/Tesselware/DisplayDock` и не требует прав администратора.

Bootstrapper встраивает portable payload, проверяет пути архивных записей и создает `uninstall.ps1` в каталоге установки.

## Удаление

Установленную версию можно удалить через «Приложения» Windows или созданный Inno Setup деинсталлятор. Локальные данные пользователя остаются в `%LOCALAPPDATA%/Tesselware Labs/DisplayDock`, чтобы удаление приложения не стирало профили без отдельного действия.

## Ограничения

- Установщик рассчитан на Windows 11 x64.
- DisplayDock 0.2.0 применяет профили через preview, backup и undo.
- Применение профилей и обнаружение док-станций еще не включены.

