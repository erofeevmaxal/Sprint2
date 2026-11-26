# Вспомогательные проверки

## Unity без открытого окна

Из корня репозитория выполните проверку компиляции или передайте путь к
нужному Edit Mode скрипту и его точку входа.

```powershell
pwsh -NoProfile -File .\Tools\Verification\UnityHeadless\Invoke-UnityVerification.ps1 -Compile
pwsh -NoProfile -File .\Tools\Verification\UnityHeadless\Invoke-UnityVerification.ps1 -ScriptPath 'Tools/Verification/<задача>/<скрипт>.cs' -Entry '<Класс.Метод>'
```

Компиляция сначала вызывает `unity recompile` без `--focus`. При ошибке
подключения она продолжает в batch mode. Edit Mode проверка сразу
использует отдельную копию в `UnityHeadless/Artifacts/`, поэтому работает
и когда основной проект открыт. В копию попадают сохранённые файлы, включая
незакоммиченные изменения и новые файлы. Проверки читают сцены и prefab
с диска. Команды подготовки ресурсов и действия, которым нужна текущая
сцена открытого редактора, выполняются через подключённый Unity CLI.

Первый импорт может занять несколько минут. Повторные запуски используют
тот же `Library`. Журналы лежат в `UnityHeadless/Artifacts/`, а вложенные
`Artifacts` внутри копии содержат файлы, созданные проверочными скриптами.
Если песочница завершает Unity ошибкой доступа к лицензии или локальному
Pipeline, повторите вызов через разрешённый запуск вне песочницы.

## Пассивные улучшения и новые постройки

`PassiveBuildings/UpgradeChecks.cs`, `BuildingChecks.cs` и `AssetChecks.cs`
проверяют сочетания предметов, расход краски, рикошеты, дистанционный забор,
орудия, генератор, пулы и baking. Запускаются через Unity CLI `run_script`
без Play Mode. Команды и параметры: [passive-upgrades-and-buildings.md](../../docs/passive-upgrades-and-buildings.md).

## Стрельба роботов

Настройки и программа робота 2: [robot-shooting.md](../../docs/robot-shooting.md).
`RobotShooting/RobotShootingChecks.cs` проверяет захват фигур, кулдаун, расход
краски, наведение, дальность, попадания, категории объектов и baking ресурсов.
`RobotShooting/PrepareRobotShooting.cs` сохраняет готовые ресурсы.
Проверки выполняются через Unity CLI `run_script` без запуска игры.
Результаты и резервная копия черновика хранятся в `RobotShooting/Artifacts/`.

## Клетки и результаты раунда

Подготовка клеток и экрана результатов, проверки таймера/подсчёта/baking и статические preview-кадры описаны в [territory-and-round-results.md](../../docs/territory-and-round-results.md). Скрипты находятся в `Territory/`, кадры — в игнорируемой `Territory/Artifacts/`. Все проверки выполняются через Unity CLI без запуска игры.

Проверка совместимости после переноса арены в `WorldObjects` запекает обе SubScene вместе и проверяет связь ECS-владения с отображением в `Main`:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/MainMerge/MergedSceneChecks.cs --entry MergedSceneChecks.Run
```

`MainMerge/PrepareMergedTerritory.cs` использован для переноса существующего отображения в отдельный prefab в Main без пересоздания клеток и точек спавна.

Здесь хранится временный и служебный код для проверки проекта. Он не входит
в Unity Assets и не используется игровыми модулями. Скрипты группируются
по задаче; результаты запусков складываются в игнорируемые подпапки `Artifacts`.

## Начальные объекты карты

`WorldSpawning/PrepareWorldObjectAssets.cs` и `WorldSpawning/PrepareSpawnScene.cs`
использованы для первоначального сохранения префабов, пула и SubScene.
Для изменения состава объектов редактируйте сохранённый `DefaultSpawnPool.asset`,
для размещения точек — `Assets/Game/Scenes/WorldObjects.unity`.

Проверка ресурсов, baking и однократной инициализации в изолированном Edit Mode мире:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/WorldSpawning/WorldSpawnChecks.cs --entry WorldSpawnChecks.Run
```

Статическое превью размещения с примером всех четырёх POI, без запуска игры:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/WorldSpawning/CaptureWorldObjectsPreview.cs --entry CaptureWorldObjectsPreview.Run
```

Картинка сохраняется в `WorldSpawning/Artifacts/world-objects-preview.png`.

## Общая цветовая принадлежность

Проверка общего ECS-компонента у построек и роботов, трёх вариантов картинок,
сохранения кадра моргания и независимости цвета от управляющего игрока:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Affiliation/AffiliationChecks.cs --entry AffiliationChecks.Run
```

`Affiliation/ExportColorArt.cjs` экспортирует недостающие варианты из исходных SVG.
`Affiliation/PrepareAffiliation.cs` использован для первоначальной настройки prefab
и переноса прежнего поля принадлежности. Проверки не запускают игру или физический цикл.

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

Коллайдеры девяти стен запекаются из MeshFilter того же объекта в `Arena.prefab`.
Проверка их поверхности после перемещения, поворота, изменения масштаба,
Transform родителя и формы исходного меша, без запуска игры:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/ArenaCollision/ArenaColliderChecks.cs --entry ArenaColliderChecks.Run
```

`ArenaCollision/AttachWallColliders.cs` и `FinishWallColliders.cs` использованы
для разового переноса со старого `ArenaPhysics`; резервные копии находятся в
игнорируемой папке `ArenaCollision/Artifacts`.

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
## Зоны построек

Настройка префабов и конфигов (Edit Mode):

```powershell
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/BuildingZones/PrepareBuildingZones.cs --entry PrepareBuildingZones.Run
```

Проверка baking, цветов баз, границ клеток, процентов захвата и порядка систем
в отдельных ECS-мирах редактора, без запуска игры:

```powershell
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/BuildingZones/BuildingZoneChecks.cs --entry BuildingZoneChecks.Run
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/BuildingZones/CaptureBuildingZones.cs --entry CaptureBuildingZones.Run
```

Предпросмотр сохраняется в игнорируемой папке `BuildingZones/Artifacts/`.

