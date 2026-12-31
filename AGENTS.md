# SlackPark · работа с проектом

Сначала прочитай соседний [PROGRESS.md](PROGRESS.md). Отвечай по-русски. Все пути ниже относительно корня клона с папками `Assets`, `Packages`, `ProjectSettings`. Перед правками проверь `git status -sb` и текущую ветку.

## Где искать код

Unity 6000.7.1f1, C#. Основной класс `Park` разделён на partial-файлы в `Assets/`. Читай только нужные методы и места их вызова.

| Задача | Файлы в Assets |
| --- | --- |
| Ввод, игровой цикл, физика 120 Гц | Play.cs, Park.cs |
| Нагрузка, провис, контакт, промах | Webbing.cs |
| Направление прыжка и смена стропы | Jump.cs |
| Позы, зацепы, Korean и buttbounce | Transitions.cs, Hanging.cs, Rider.cs |
| Вращение, плечо, спасение и отрисовка | Flip.cs, FlipRider.cs |
| Сетевые позы, кооператив, Relay, голос | Motion.cs, Coop.cs, Room.cs, CloudRoom.cs, Voice.cs |
| Боты и соревнования | Partner.cs, Team.cs, Contest.cs, TrickRace.cs |
| Меню, настройки, звук, мобильный ввод | Overlay.cs, RoomMenu.cs, ParkSettings.cs, ParkSound.cs, WebGLTemplates/SlackPark/ |

## Что важно сохранить

- Мышь по горизонтали управляет балансом, по вертикали наклоном и группировкой. Ctrl сжимает тело, Space вытягивает. Высоту даёт раскачка. W/S освобождают ноги, Q/E меняют опору в зависимости от позы.
- Разделяй поступательный импульс и вращение. Поздняя группировка позволяет сделать сальто на месте. Раскрытие ручное, без автодокрутки и лимита в один оборот.
- Проверяй зеркальные стойки, оба направления взгляда, переходы туда и обратно. При промахе стропа не должна толкать игрока в воздухе. При изменении поз проверь и удалённое отображение в Motion.cs.

## Локальная проверка Windows

Открой проект в Unity с модулем Windows x64, дождись импорта и открой `Assets/Training.unity`. Для локальной сборки выбери Slack Park → Use LAN only, затем Slack Park → Build Windows. В PowerShell из корня проекта запусти проверку собранного игрока.

```powershell
.\QuickSide.ps1
$p = Start-Process .\Build\SlackPark.exe -ArgumentList '-batchmode -nographics -silent -jumpCheck -logFile jump-check.log' -PassThru -Wait -WindowStyle Hidden
$p.ExitCode
Select-String -Path .\jump-check.log -Pattern 'Jump .* ok|FAILED|Exception'
```

Запускай подходящие проверки по одной, заменяя `-jumpCheck` и имя лога. Есть `-flipCheck`, `-poseCheck`, `-hangCheck`, `-parkTest`, `-roomTest clearance`. Проверяй код выхода и результаты в логе. Для ручной игры запускай `Build/SlackPark.exe` без аргументов.

## Сборка и публикация

- Для онлайна привяжи проект в Project Settings → Services и выбери Slack Park → Enable Unity Relay. Не публикуй локальные идентификаторы и секреты. Для сборки Windows с Relay используй метод `ParkBuild.BuildOnline` в Unity batchmode. Результат появится в `Online/SlackPark.exe`.
- Для веба нужны Unity Web Build Support и Python 3. Проверь путь к Unity в `WebPreview.py`. После настройки Relay выполни `python WebPreview.py build`, затем `python WebPreview.py serve` для локальной проверки на порту 8176. Проверь свежесть `SlackPark-itch.zip` и лог `work/BrowserBuild.log`. Папка `work/BrowserBuild` содержит копию проекта. Не включай её в коммит.
- Публикуй только по запросу. Для [GitHub](https://github.com/sam-moshenko/SlackPark) сверяй исходники с актуальным main, проверяй diff, исключай локальные секреты, логи, кэши и сборки. Изменение `VERSION` в main запускает `.github/workflows/unity-windows.yml`. Дождись тестов, аттестации и публикации, проверь тег, ZIP и SHA-256. Тег вручную заранее не создавай.
- Для [itch.io](https://mrwvid.itch.io/slack-park) загрузи свежий ZIP, проверь флажок «This file will be played in the browser», сохрани и проверь вход в парк с публичной страницы.

После крупной итерации обнови PROGRESS.md. Замени устаревшие сведения, отдели локальные правки от опубликованных и перечисли только реально выполненные проверки. При изменении архитектуры или команд поправь и этот файл.
