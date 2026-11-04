# Игровой арт

Buildings.png: общий лист 5 × 3. Столбцы: Generator, Reservoir, Beacon, Cannon, PlayerBase. Ряды: Neutral, Blue, Red. Имена и fileID спрайтов сохранены, координаты обновлены под новые рисунки.

Buildings/*Parts.png: отдельный лист деталей каждой постройки. Три ряда палитр: Neutral, Blue, Red. Нарезка по непрозрачным границам частей хранится в .meta. Префабы собираются из этих частей; центр каждого спрайта используется как pivot. Размер корпусов — около 1.8 единицы.

Generator: Body, Rotor/Lens. Reservoir: Mount, Tank, Cap, Outlet. Beacon: Body, Panel, Antenna/Light. Cannon: Mount, Turret/Barrel. PlayerBase: Body, Door, LeftChimney, RightChimney. Вложенность позволяет поворачивать механизм вместе с присоединённой деталью. Ключи анимации пока не добавлены.

Robots.png: сетка 8 × 6, клетки 256 × 256. На каждый цвет два ряда: Idle, 12 кадров blink, 3 запасные клетки. Порядок цветов: Neutral, Blue, Red.

Листы импортируются как Multiple. Layout.json перечисляет общий атлас и кадры роботов; точные прямоугольники частей сохранены в .meta отдельных листов.

Source~ содержит оригиналы и прежние метаданные для редактирования. Unity не импортирует эту папку. UI, Materials и Meshes содержат остальной игровой арт; GUID сохранены при переносе.
