# Техническая архитектура

## Решение для MVP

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

`DisplayDock.Infrastructure` связывает контракты с Windows и локальными файлами. `WindowsDisplayProbe` только читает `Screen.AllScreens`. Он не вызывает `SetDisplayConfig`, не меняет разрешение и не трогает реестр.

`DisplayDock.App` создает провайдеры, запускает асинхронное сканирование и переводит результаты в ViewModel. Команды UI не обращаются к Win32 напрямую.

## Используемые API Windows

### Реализовано в MVP

- `System.Windows.Forms.Screen.AllScreens` дает список экранов, границы, системное имя и основной экран.
- `Environment.SpecialFolder.LocalApplicationData` задает безопасный каталог локальных данных пользователя.

Поля производителя, EDID, частоты обновления, HDR и точного типа подключения пока не заполняются. Для `DpiScale` используется значение `1.0`, чтобы UI явно показывал ограничение текущего провайдера.

### Следующий read-only адаптер

Для расширенного discovery нужен отдельный `WindowsDisplayConfigurationProvider`:

- `QueryDisplayConfig` и `DisplayConfigGetDeviceInfo` для топологии и имени источника.
- чтение EDID через Display Configuration API и SetupAPI.
- `Windows.Devices.Enumeration` для PnP и USB устройств.
- vendor adapters для Thunderbolt и DisplayLink при наличии документированного API.

Применение конфигурации через `SetDisplayConfig` намеренно не входит в MVP. Перед его добавлением понадобятся preview diff, подтверждение, таймаут, rollback и тестовый режим без изменений.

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

MVP хранит JSON в `%LOCALAPPDATA%/Tesselware Labs/DisplayDock/profiles.json`. Файл содержит локальные демо-профили, которые создаются при первом запуске. Схема версионирования JSON будет добавлена перед публичным импортом.

Структура записи профиля:

```json
{
  "id": "guid",
  "name": "Рабочий стол",
  "workspace": "Домашний офис",
  "displayCount": 2,
  "compatibility": "Совместим",
  "lastApplied": "2026-01-15T10:42:00+03:00",
  "displayLabels": ["Главный монитор", "Монитор 2"]
}
```

### Настройки

`settings.json` содержит только тему и последний раздел. Серийные номера, EDID и содержимое экрана в MVP не записываются.

## Ошибки и диагностика

Ошибки discovery показываются на главном экране и не завершают процесс приложения. Ошибки локального JSON показываются внутри раздела профилей. Следующим шагом станет структурированный журнал с кодами событий и ручной сборкой support bundle.

## Ограничения MVP

- WPF используется как fallback до доступности WinUI 3.
- Обнаруживаются экраны, видимые через `Screen.AllScreens`.
- Док-станции пока представлены безопасной заглушкой, без PnP-провайдера.
- Профили можно читать и обновлять локально, но нельзя применять к Windows.
- UI использует русские строки напрямую в MVP. Ресурсные `.resw` или `.resx` нужно вынести перед добавлением английской локали.

