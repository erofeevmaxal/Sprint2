# Половины поля и восстановление краски

Проверки выполняются в редакторе, без Play Mode:

```powershell
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\FieldAndPaint\FieldAssetChecks.cs --entry FieldAssetChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\FieldAndPaint\PaintRecoveryChecks.cs --entry PaintRecoveryChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\FieldAndPaint\BuildingSupplyChecks.cs --entry BuildingSupplyChecks.Run
```

`PrepareFieldAndPaint.Run` сохраняет начальные цвета клеток, удаляет точки баз,
компоненты источников и их индикаторы. Шкала роботов остаётся.
`PrepareFieldAndPaint.RebuildNavigation` обновляет навигацию после удаления баз.
Старые определения снабжения оставлены неиспользуемыми; они не подключены
к игровой логике и не назначены префабам.

Временные результаты следует сохранять в игнорируемой подпапке `Artifacts/`.
