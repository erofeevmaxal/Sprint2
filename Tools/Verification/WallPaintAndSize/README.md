# Покраска при движении и увеличение размеров

Проверки выполняются в редакторе, без Play Mode:

```powershell
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\WallPaintAndSize\WallTrailChecks.cs --entry WallTrailChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\WallPaintAndSize\RobotSizeChecks.cs --entry RobotSizeChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\ProjectilePhysics\ProjectilePhysicsChecks.cs --entry ProjectilePhysicsChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\FieldAndPaint\PaintRecoveryChecks.cs --entry PaintRecoveryChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\FieldAndPaint\BuildingSupplyChecks.cs --entry BuildingSupplyChecks.Run
unity recompile --project-path .\CodeWars2
```

Проверяются неподвижная фигура и покраска после смещения/поворота, смена
владельца, отскоки от своих построек, вылет из пушки и возвращение к ней.
Размеры проверяются в сохранённых префабах, сценах, после baking и при выпуске пуль.

`PrepareRobotSizes.Run` сохраняет масштаб спрайтов 1,2 и радиус коллайдеров
1,1, затем пересчитывает навигацию с радиусом агента 1,3. Скрипт можно
повторить: размеры задаются явно и не увеличиваются ещё раз.

Историческая общая проверка `Walls/WallChecks.cs` ожидает 15 фигур, тогда
как в текущей сцене их 10; она останавливается на проверке состава сцены.
Целевые проверки выше не зависят от старой раскладки.

Временные результаты хранить в игнорируемой подпапке `Artifacts/`.
