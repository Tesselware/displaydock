# Установщик DisplayDock

## Portable ZIP

Из корня проекта выполните:

```powershell
.\scripts\package.ps1
```

Архив появится в `release/Tesselware-DisplayDock-0.1.0-win-x64.zip`. По умолчанию публикация self-contained, поэтому .NET Runtime не требуется. Нужна Windows 11 x64.

## Inno Setup

Исходник установщика находится в `installer/DisplayDock.iss`. Для сборки нужен Inno Setup 6 и команда:

```powershell
.\scripts\build-installer.ps1
```

Если `ISCC.exe` не найден, скрипт завершает работу с предупреждением и оставляет готовый portable ZIP. Установка выполняется в `%LOCALAPPDATA%/Programs/Tesselware/DisplayDock` и не требует прав администратора.

## Удаление

Установленную версию можно удалить через «Приложения» Windows или созданный Inno Setup деинсталлятор. Локальные данные пользователя остаются в `%LOCALAPPDATA%/Tesselware Labs/DisplayDock`, чтобы удаление приложения не стирало профили без отдельного действия.

## Ограничения

- Установщик рассчитан на Windows 11 x64.
- DisplayDock 0.1.0 только читает конфигурацию дисплеев.
- Применение профилей и обнаружение док-станций еще не включены.
