# Клетки и результаты раунда

## Настройки в Unity

- Длительность: `Assets/Game/Match/Prefabs/MatchState.prefab` → `MatchAuthoring` → `Round Duration Seconds`. По умолчанию 120; изменение не требует правки кода.
- Клетки: открыть SubScene `Assets/Scenes/Simulation.unity`, раскрыть `ArenaCells`, выбрать клетку. `ArenaCellAuthoring` хранит координаты и `Initial Owner`. В сохранённом поле все клетки нейтральны.
- Для ручной проверки подсчёта можно перед Play Mode задать нескольким клеткам `Blue`/`Red` через Inspector и уменьшить длительность. Это начальная настройка сцены, не игровая механика покраски.
- Экран результатов: `Assets/Game/Presentation/Results/Prefabs/RoundResults.prefab`. `Collection Seconds` и `Flight Seconds` регулируют длительность представления результата.

## Модули

| Папка | Содержимое |
| --- | --- |
| `Arena/Cells/Components` | Координаты и владелец клетки |
| `Arena/Cells/Authoring` | Данные для baking сохранённых экземпляров |
| `Arena/Cells/CellCoordinates.cs` | Преобразование координат мира в клетку |
| `Match/Components` | Часы, конечный счёт и снимок клеток |
| `Match/Systems` | Завершение по времени и одноразовый подсчёт |
| `Composition/SimulationComposition.cs` | Общий порядок систем |
| `Presentation/Arena` | Отображение владения через цвет вершин |
| `Presentation/Results` | Перелёт квадратов, свободные кучи, счётчики |
| `Editor/Territory` | Подготовка сохранённых ресурсов в Edit Mode |

Клетки имеют шаг 1 и совпадают с существующей сеткой. Отображение обрезано по контуру пола. Клетки под стенами и базами пока не исключаются. Неполная клетка на краю даёт то же одно очко. Нейтральные клетки не учитываются. Цвет — представление владельца, а не отдельное игровое правило.

После переноса арены в `WorldObjects` отображение окраски сохранено отдельным `Assets/Game/Arena/Cells/Assets/TerritoryView.prefab` в сцене `Main`. Его `ArenaCellsView` читает клетки из ECS. Данные клеток по-прежнему находятся в `Simulation`; в `WorldObjects` остаются арена, новые коллайдеры и точки спавна. MonoBehaviour отображения не помещается в запекаемую SubScene.

Порядок конца тика: действия и физика → часы → подсчёт. По истечении времени сохраняются `RoundResult` и буфер `ScoredCell`, затем поле сбрасывается. Отображение работает со снимком и не зависит от последующего состояния клеток. Ничья, включая 0:0, отображается явно. Новый раунд и серия побед ещё не реализованы.

## Подготовка и проверки

Все скрипты запускаются через Unity CLI, без Play Mode:

```powershell
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Territory/PrepareTerritory.cs --entry PrepareTerritory.Run
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Territory/TerritoryChecks.cs --entry TerritoryChecks.Run
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/Territory/CaptureTerritory.cs --entry CaptureTerritory.Run
```

Первая команда заново подготавливает клетки и представление из текущего меша пола; ручные настройки отдельных клеток в этих ресурсах нужно сохранять отдельно перед повторной подготовкой. Подготовка общей симуляции также вызывает подготовку территории, чтобы при пересоздании SubScene клетки не терялись.

Проверки используют изолированные ECS-миры и временную preview-сцену. Кадры синтетического поля и результатов 600:300 сохраняются в игнорируемом `Tools/Verification/Territory/Artifacts`. Они не задают начальную покраску игровых ресурсов.

Ручная проверка владельцем: запустить Main, подготовить программы, нажать «Готов»; проверить таймер, остановку, начальные цвета тестовых клеток, сборку куч, растущие счётчики и кнопку пропуска. Без начальных цветов результат будет 0:0, так как игровая покраска намеренно не добавлена.
