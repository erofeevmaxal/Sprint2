# Вспомогательные проверки

## Клетки и результаты раунда

Подготовка клеток и экрана результатов, проверки таймера/подсчёта/baking и статические preview-кадры описаны в [territory-and-round-results.md](../../docs/territory-and-round-results.md). Скрипты находятся в `Territory/`, кадры — в игнорируемой `Territory/Artifacts/`. Все проверки выполняются через Unity CLI без запуска игры.

Здесь хранится временный и служебный код для проверки проекта. Он не входит
в Unity Assets и не используется игровыми модулями. Скрипты группируются
по задаче; результаты запусков складываются в игнорируемые подпапки `Artifacts`.

## Исполнители и запуск симуляции

Подготовка сохранённых prefab, физической SubScene и оболочки в открытой Main,
без входа в Play Mode:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Simulation/PrepareSimulation.cs --entry PrepareSimulation.Run
```

Проверки профилей движения, независимого исполнения, ожидания результата,
готовности, предупреждений и ссылок сохранённых ресурсов:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Simulation/SimulationChecks.cs --entry SimulationChecks.Run
```

Baking сохранённой SubScene и сериализация ECS-данных:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Simulation/BakingChecks.cs --entry BakingChecks.Run
```

Проверки создают только временные изолированные ECS-миры в Edit Mode,
не запускают игровую сцену или физическую симуляцию. Проверку самой игры,
визуального движения и столкновений в Play Mode выполняет владелец проекта.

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

## Поле и idle роботов

Подготовка сохранённых ресурсов и Main, без Play Mode:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Arena/PrepareArenaPreview.cs --entry PrepareArenaPreview.Run
```

Проверка четырёх роботов, префабов, viewport и кадров idle в Edit Mode:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Arena/ArenaPreviewChecks.cs --entry ArenaPreviewChecks.Run
```

Статический рендер поля сохраняется в `Arena/Artifacts/arena-preview.png`:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Arena/CaptureArenaPreview.cs --entry CaptureArenaPreview.Run
```

Обновление и проверка компонента перетаскивания/зума в сохранённом viewport:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Arena/UpdateArenaNavigation.cs --entry UpdateArenaNavigation.Run
```
