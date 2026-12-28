# Техническая архитектура

## Решение для desktop release

В среде разработки нет установленного WinUI 3 workload и шаблона Windows App SDK. Поэтому MVP собран на WPF с `.NET 8`. Визуальные ресурсы, навигация, состояния и тема сделаны в Fluent-подходе Windows 11. Переход на WinUI 3 можно выполнить после стабилизации доменного слоя, потому что `DisplayDock.Core` не зависит от WPF.

Первая сборка рассчитана на Windows 11 23H2 или новее. Текущий проект собирается с Windows targeting support на .NET 8.

## Структура решения

```text
DisplayDock.slnx
├─ src/DisplayDock.Core
│  ├─ Models                 доменные записи и локализуемые значения
│  ├─ Contracts              интерфейсы провайдера дисплеев и хранилищ
│  └─ Services               чистые функции для сводок и проверки данных
├─ src/DisplayDock.Infrastructure
│  ├─ WindowsDisplayProbe    read-only discovery через System.Windows.Forms
│  ├─ JsonProfileStore       профили в LocalApplicationData
│  └─ JsonSettingsStore      тема и последний раздел
├─ src/DisplayDock.App
│  ├─ MainWindow.xaml        окно, навигация и состояния
│  ├─ ViewModels             состояние UI и команды
│  └─ App.xaml               Fluent-подобные ресурсы светлой и темной темы
└─ tests/DisplayDock.Tests
   ├─ DisplaySummaryServiceTests
   └─ JsonStoreTests
```

## Границы модулей

`DisplayDock.Core` содержит `MonitorSnapshot`, `DisplaySnapshot`, `ProfileSummary`, `AppSettings` и контракты сервисов. В нем нет ссылок на WPF, реестр, SQLite или Windows API.

`DisplayDock.Infrastructure` связывает контракты с Windows и локальными файлами. `WindowsDisplayProbe` только читает `Screen.AllScreens`. `WindowsDisplayConfigurator` изолирует write API и вызывается только из подтвержденного preview-flow.

`DisplayDock.App` создает провайдеры, запускает асинхронное сканирование и переводит результаты в ViewModel. Команды UI не обращаются к Win32 напрямую.

## Используемые API Windows

### Реализовано в 0.2.0

- `System.Windows.Forms.Screen.AllScreens` дает список экранов, границы, системное имя и основной экран.
- `Environment.SpecialFolder.LocalApplicationData` задает безопасный каталог локальных данных пользователя.

Поля производителя, EDID, частоты обновления, HDR и точного типа подключения пока не заполняются. Для `DpiScale` используется значение `1.0`, чтобы UI явно показывал ограничение текущего провайдера.

### Следующий discovery адаптер

Для расширенного discovery нужен отдельный `WindowsDisplayConfigurationProvider`:

- `QueryDisplayConfig` и `DisplayConfigGetDeviceInfo` для топологии и имени источника.
- чтение EDID через Display Configuration API и SetupAPI.
- `Windows.Devices.Enumeration` для PnP и USB устройств.
- vendor adapters для Thunderbolt и DisplayLink при наличии документированного API.

Применение конфигурации реализовано через `ChangeDisplaySettingsEx`, потому что этот API подходит для пошагового режима Windows desktop. Перед каждым apply используются preview, подтверждение, backup и rollback.

## Поток данных

```text
MainViewModel.InitializeAsync
  ├─ ISettingsStore.LoadAsync
  ├─ IProfileStore.LoadAsync
  └─ IDisplayProbe.ScanAsync
       └─ DisplaySnapshot
            ├─ MonitorCardViewModel
            └─ DeviceRowViewModel
```

Сканирование асинхронное. Кнопка блокируется на время операции, а исключение переводится в понятное состояние на экране. Никакие изменения в системе не выполняются.

## План данных

### Профили

DisplayDock хранит JSON в `%LOCALAPPDATA%/Tesselware Labs/DisplayDock/profiles.json`. При первом запуске создаются два стартовых профиля. Legacy summary profiles из 0.1.0 мигрируют в полные `displays` записи при первом чтении.

Структура записи профиля:

```json
{
  "id": "guid",
  "name": "Рабочий стол",
  "workspace": "Домашний офис",
  "compatibility": "Совместим",
  "lastApplied": "2026-01-15T10:42:00+03:00",
  "displays": [
    { "deviceName": "\\\\.\\DISPLAY1", "label": "Главный монитор", "width": 1920, "height": 1080, "positionX": 0, "positionY": 0, "orientation": 0, "refreshRate": 60, "isPrimary": true }
  ]
}
```

### Настройки

`settings.json` содержит тему, последний раздел, подтверждение перед apply, последний примененный профиль и состояние горячих клавиш. Серийные номера, EDID и содержимое экрана не записываются.

## Ошибки и диагностика

Ошибки discovery и apply показываются в интерфейсе и не завершают процесс приложения. Ошибки локального JSON показываются внутри раздела профилей. Следующим шагом станет структурированный журнал с кодами событий и ручной сборкой support bundle.

## Write-flow 0.2.0

`WindowsDisplayConfigurator` строит `ApplyPreview`, затем применяет режимы через `ChangeDisplaySettingsEx` с флагами `CDS_UPDATEREGISTRY` и `CDS_NORESET`. После каждого устройства выполняется проверка native return code. Commit вызывается только после подготовки всех режимов.

До вызова write API ViewModel показывает preview. После успешного применения `ApplyHistoryEntry` сохраняет `Before` и `After`. Undo передает `Before` обратно в configurator. При ошибке configurator делает попытку восстановить `Before` и возвращает native code в историю.

## Ограничения 0.2.0

- WPF используется как fallback до доступности WinUI 3.
- Обнаруживаются экраны, видимые через `Screen.AllScreens`.
- PnP discovery док-станций еще не добавлен.
- Undo зависит от доступности тех же системных имен дисплеев.
- Профили сопоставляют дисплеи по `DISPLAYn`, без EDID fingerprint.
- UI использует русские строки напрямую. Ресурсные `.resw` или `.resx` нужны перед добавлением английской локали.

