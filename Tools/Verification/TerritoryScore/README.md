# Шкала контроля территории

Все команды выполняются из корня репозитория. Play Mode не используется.

```powershell
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\TerritoryScore\PrepareTerritoryScore.cs --entry PrepareTerritoryScore.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\TerritoryScore\TerritoryScoreChecks.cs --entry TerritoryScoreChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\TerritoryScore\CaptureTerritoryScore.cs --entry CaptureTerritoryScore.Run
unity recompile --project-path .\CodeWars2
```

`PrepareTerritoryScore` сохраняет префаб шкалы и подключает его в панель
симуляции. `TerritoryScoreChecks` проверяет текущий и конечный счёт,
передачу всей вместимости владельцу фигуры, исключение нейтральных фигур
и заблокированных клеток, заморозку результата и выбор победителя.
Также проверяются полосы, таймер, портреты и пропуск нажатий.

`CaptureTerritoryScore` рендерит сохранённый префаб в отдельной сцене
предпросмотра редактора при ширине 660 и 420 пикселей. Второй кадр
показывает нейтральный промежуток. PNG находятся в игнорируемой
подпапке `Artifacts/`.

Целевые проверки прошли. Историческая `Territory/TerritoryChecks.Run`
проходит проверку таймера и итогового подсчёта, затем останавливается
на существующем расхождении ассетов поля: 1341 авторская клетка и 1364
визуальных. Эти ассеты задача шкалы не меняет. Также старая проверка
всё ещё ожидает полностью нейтральное начальное поле.
