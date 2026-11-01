# Вспомогательные проверки

Здесь хранится временный и служебный код для проверки проекта. Он не входит
в Unity Assets и не используется игровыми модулями. Скрипты группируются
по задаче; результаты запусков складываются в игнорируемые подпапки `Artifacts`.

## Компилятор блоков

Чистые проверки дерева команд и ошибок компиляции:

```sh
dotnet run --project Tools/Verification/BlockCompiler/CompilerChecks.csproj
```

Те же проверки в открытом Unity Editor через CLI, без Play Mode:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/BlockCompiler/BlockProgramCompilerChecks.cs --entry BlockProgramCompilerChecks.Run
```

Проверка XML UBlockly и ссылок префабов без изменения ресурсов:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/BlockCompiler/UnityBlockChecks.cs --entry UnityBlockChecks.Run
```

`Legacy/` содержит перенесённые разовые скрипты прошлых проверок и настройки.
Они оставлены как справочный материал и автоматически не запускаются;
часть относится к удалённой демонстрации. Подготовка настоящих ресурсов
редактора остаётся в штатных инструментах `Assets/Game/Editor`.
