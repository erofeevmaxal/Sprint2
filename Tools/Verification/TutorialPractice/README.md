# Проверка практики обучения

`PracticeStateChecks.cs` проверяет счётчик практики на заданных выборках без
создания ECS-сущностей или объектов сцены. Его можно запускать в Edit Mode:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/TutorialPractice/PracticeStateChecks.cs --entry PracticeStateChecks.Run
```

Проверяются защита от старых назначений, выбор нужной вкладки и обычного робота,
три новые атаки и ожидание, незавершённый маршрут у препятствия, секунда покоя
после маршрута, повторное время симуляции, смена робота/программы/раунда,
повтор попытки и перемещение вкладки. Новая регрессия проверяет сдвиг индекса
во время ожидания назначения: устаревший номер программы в ECS не позволяет
выбрать робота соседней вкладки. Попытка прерывается, «Повторить» запоминает
текущие назначения и требует нового назначения учебной программы. Переименование
без смены индекса и сдвиг вкладки после выбора конкретного робота сохраняют
наблюдение. Тест не меняет документы или PlayerPrefs.

`PracticePlayModeChecks.cs` использует обычные API `DeploymentSystem.Deploy` и
`Assign`, затем передаёт настоящие выборки `TutorialPracticeReader` в
`TutorialPracticeState`. Запускайте в открытой Main, в Play Mode без паузы и при
достаточном эликсире. Проверка последовательно выполняет «Стрелка» и «Короткий
обход» на одном новом обычном роботе. Вкладки и документы редактора не меняются:
для назначения используется диагностический слот `-1`.

Из корня репозитория:

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/TutorialPractice/PracticePlayModeChecks.cs --entry PracticePlayModeChecks.Start
unity --format json command --project-path CodeWars2 run_script --file ../Tools/Verification/TutorialPractice/PracticePlayModeChecks.cs --entry PracticePlayModeChecks.Inspect
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/TutorialPractice/PracticePlayModeChecks.cs --entry PracticePlayModeChecks.Stop
```

`Start` возвращает сразу; `Inspect` показывает прогресс и итог `PASS` либо `FAIL`.
Наблюдатель снимается автоматически по завершении, ошибке, смене раунда или через
90 секунд. `Stop` отменяет незавершённое наблюдение. Размещённый робот остаётся
в текущем раунде. Для повторного запуска нужен ещё один свободный участок своей
территории либо новый раунд.

Это проверка игровых API и счётчика практики, а не физического перетаскивания
вкладки, нажатия кнопок или внешнего вида панели. Счётчики расстояния и поворота
в отчёте служат наблюдаемыми данными и не определяют успешность учебных шагов.
Вывод `Inspect` можно сохранить через `tee` в игнорируемой папке
`Tools/Verification/TutorialPractice/Artifacts/`.

## Интерфейс и ресурсы

`TutorialPracticeUiChecks.Run` проверяет сохранённый TutorialPanel в Edit Mode:
Practice binding, навигацию, три кнопки инструментов, подписи и границы на
четырёх размерах панели, состояния практики, прокрутку и возврат к обычным шагам.
Игровой редактор не создаётся, PlayerPrefs не меняются.

```sh
unity command --project-path CodeWars2 run_script --file ../Tools/Verification/TutorialPractice/TutorialPracticeUiChecks.cs --entry TutorialPracticeUiChecks.Run
```

`PreparePractice.Run` вызывает обычный TutorialAssets builder в Edit Mode.
`PreviewPractice.Open` открывает вступление через кнопку практики в работающем
обучении и не добавляет программ.

9 декабря 2026 года: PracticeStateChecks, TutorialPracticeUiChecks и
PracticePlayModeChecks завершились PASS в Unity 6000.3.7f1. После исправления
гонки индексов повторный PracticeStateChecks также прошёл PASS, включая
регрессию ожидания назначения при сдвиге вкладки и защиту повторной попытки
от старых назначений. При первом запуске игровой проверки Main ещё загружался;
после готовности матча новый Start прошёл.
