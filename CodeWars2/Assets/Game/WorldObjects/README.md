# Объекты окружения

Базы размещены экземплярами `PlayerBase/PlayerBase.prefab` в сцене
`Assets/Game/Scenes/WorldObjects.unity`. `WorldObjectAuthoring` запекает команду,
здоровье и размер начальной территории из конфигурации базы.
`StartingTerritorySystem` окрашивает эту территорию в начале раунда.

Графика базы хранится в `Assets/Art/Buildings/PlayerBaseParts.png`. На каждой
части базы `ColorSpritesAuthoring` задаёт спрайты для трёх палитр. Источник
цвета для всех частей находится на корневой сущности базы.

Стены и фигуры находятся в `Walls/`. `WallAuthoring` задаёт их физику и ёмкость
краски. `WallPaint` хранит количество краски каждой команды. Подробности
описаны в [walls.md](../../../../docs/walls.md).

Роботы используют тот же компонент `ColorAffiliation`. `RobotIdleView`
выбирает кадры нужной палитры, а `RobotIdentity` задаёт управление и связь
с программой.
