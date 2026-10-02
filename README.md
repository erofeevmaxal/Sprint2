# Sprint2 — квадратный маршрут

Unity **6000.3.7f1**, Entities **1.4.4**, Netcode for Entities **1.14.3**,
Entities Graphics **1.4.8**, URP. Проект Unity находится в `CodeWars2`.

## Игра

Открой `Assets/Game/Scenes/Main.unity` и нажми Play. Выбери **Создать хост**
или **Подключиться как клиент**. Хост одновременно является сервером и игроком.
Соединение ограничено текущим компьютером: `127.0.0.1:7979`, интернет не нужен.

Поле состоит из 12×12 плиток размером 1×1 с промежутками 0.15.
Каждому игроку сервер выделяет свободный участок 3×3 плитки.
Квадрат автоматически обходит его периметр по центрам крайних плиток:
сторона маршрута — два шага между плитками (2.3 единицы), полный круг — 9.2.
Скорость — 1.8 единицы/сек. Все игроки видят одинаковое движение.
Участки нумеруются слева направо, начиная с нижнего ряда; максимум 16 игроков.
После отключения игрок и его участок освобождаются.

## Два игрока на одном компьютере

1. Собери игру через `Sprint2 > Build Windows` в Unity.
2. Открой `CodeWars2/Builds/Windows/Sprint2.exe` дважды.
3. В первом окне выбери **Создать хост**.
4. Во втором — **Подключиться как клиент**.
5. На поле должны быть два цветных квадрата, в обоих окнах счётчик — 2.
   Неактивное окно продолжает работать. Кнопка **В меню** отключает игрока.

Можно оставить хост в Unity Play Mode, а клиентом запустить собранную игру.
Два хоста на одном порту одновременно запускать нельзя.

Автоматический запуск двух окон из PowerShell в корне репозитория:

```powershell
./Tools/Start-LocalTest.ps1
```

Для скачанного GitHub-артефакта:

```powershell
./Tools/Start-LocalTest.ps1 -GamePath 'C:/Games/Sprint2/Sprint2.exe'
```

Скрипт передаёт `-role host` / `-role client`; без этих аргументов появляется меню.
Журналы двух окон сохраняются рядом с игрой как `host.log` и `client.log`.
Распаковывай **весь** архив сборки: exe, папка данных и DLL нужны вместе.

## Сцена и код

- `Assets/Game/Scenes/Main.unity`: камера, меню из префаба, ссылка на Board SubScene.
- `Assets/Game/Scenes/Board.unity`: 144 экземпляра префаба плитки и BoardAuthoring.
  Чтобы редактировать поле, открой эту подсцену в редакторе.
- `Assets/Game/Prefabs`: Tile, PlayerSquare (сетевой ghost), ConnectionMenu.
- `Assets/Game/Board`: параметры поля и преобразование authoring в ECS.
- `Assets/Game/Networking`: создание миров, локальное соединение, запрос входа и спавн.
- `Assets/Game/Players`: компоненты, цвет и движение по квадрату.
- `Assets/Game/Simulation/GameSystemGroups.cs`: единое место регистрации и порядка
  игровых систем; сначала подключение, затем серверное движение.
- `Assets/Game/UI`: только интерфейс и жизненный цикл сессии.
- `Assets/Game/Editor`: инструменты первоначальной подготовки сцены и сборки.

Геометрия поля сохранена в сцене и запекается в entities. Во время игры поле и
интерфейс не генерируются кодом. Сервер создаёт игрока из запечённого префаба,
а Netcode передаёт клиентам позицию, владельца, номер участка и цвет.
`Create Game Scene` — одноразовый инструмент редактора; существующую Main не перезаписывает.

## Unity CLI

В проект подключён `com.unity.pipeline`. Обычный рабочий процесс:

```powershell
unity open ./CodeWars2
unity status --json
unity command recompile --project-path ./CodeWars2
unity command recompile_status --project-path ./CodeWars2
```

Сборка из CLI при **закрытом** редакторе этого проекта:

```powershell
unity build ./CodeWars2 --target StandaloneWindows64 --execute-method Sprint2.Editor.WindowsBuild.Build
```

## Автосборка при push в GitHub

Workflow `.github/workflows/build-windows.yml` запускается при каждом push
и вручную через **Actions → Build Windows → Run workflow**.
Он собирает Windows x64 и сохраняет результат как артефакт `Sprint2-Windows-<номер>`
на 14 дней. Версия Unity закреплена и совпадает с проектом.

Однократно настрой в репозитории **Settings → Secrets and variables → Actions**:

- `UNITY_LICENSE` — содержимое файла лицензии Unity Personal (`.ulf`).
- `UNITY_EMAIL` — email Unity-аккаунта для CI.
- `UNITY_PASSWORD` — пароль этого аккаунта.

Лицензию и учётные данные добавляй только в GitHub Secrets, не в файлы проекта.
Порядок получения лицензии описан в [инструкции GameCI](https://game.ci/docs/github/activation/).
Workflow явно сообщит, какого секрета не хватает. Настройки секретов и успешный
облачный запуск нужно проверить в GitHub после push; наличие YAML само по себе
не подтверждает работоспособность лицензии на runner.

Скачать игру: **Actions → успешный Build Windows → Artifacts → Sprint2-Windows-…**.
