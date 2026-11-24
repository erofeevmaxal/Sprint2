# Полёт пуль и удаление дальности

Проверки выполняются через Unity CLI в режиме редактора без Play Mode:

```powershell
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\ProjectilePhysics\ProjectilePhysicsChecks.cs --entry ProjectilePhysicsChecks.Run
unity command run_script --project-path .\CodeWars2 --file ..\Tools\Verification\ProjectilePhysics\ShootingBlockChecks.cs --entry ShootingBlockChecks.Run
unity recompile --project-path .\CodeWars2
```

Проверяются неограниченный полёт, пересечение чужих и нейтральных клеток,
диагонали и отрицательные координаты, зеркальные и многократные отскоки,
поглощение с заполнением бара фигуры, смена её владельца и завершение матча.
Проверяется, что попадания пуль и луча оставляют скорость фигуры прежней.
Попадания своего цвета пополняют запас, а чужого сначала расходуют его
до серого состояния. Видимая часть луча после выстрела расхода не повторяет.
Отдельная проверка загружает старую программу с последовательными блоками
дальности и подтверждает сохранение остальных команд и целей.

`PrepareShootingBlocks.Run` обновляет два префаба стрельбы, исключает блок
дальности из регистрации и пересохраняет настройки оружия без старых полей.
`UpdateChecks.ps1` обновляет прежние проверки под удалённую дальность.
Временные результаты хранить в игнорируемой подпапке `Artifacts/`.
