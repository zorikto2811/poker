# Poker Log Viewer (WPF)

Desktop-приложение на C# / WPF для просмотра покерных логов в формате JSON.

## Требования

- Windows 10/11 x64
- .NET SDK 8.0+
- CMake 3.21+
- Visual Studio 2019/2022

## Версия SDK

Проверка локальной версии:

```bash
dotnet --version
```

Проект настроен на `net8.0-windows`.

## Сборка через CMake

```bash
cmake -B build -G "Visual Studio 17 2022"
cmake --build build --config Release
```

## Запуск

- Через Visual Studio: открыть `src/PokerLogViewer.csproj` и запустить.
- Через CLI:

```bash
dotnet run --project src/PokerLogViewer.csproj
```

## Формат тестовых данных

```json
[
  {
    "HandID": 123456789,
    "TableName": "Berlin #01",
    "Players": ["Jack", "Henry", "Daniel"],
    "Winners": ["Jack"],
    "WinAmount": "1 000,00$"
  }
]
```

## Кратко о потоках и синхронизации

- Сканирование запускается отдельным `Thread`.
- `async/await`, `Task`, `BackgroundWorker`, `ThreadPool` не используются.
- Обновление UI выполняется через `Dispatcher.BeginInvoke`.
- `ObservableCollection` изменяются только в UI-потоке.
- Ошибки парсинга/чтения отдельных файлов логируются и не приводят к падению приложения.
