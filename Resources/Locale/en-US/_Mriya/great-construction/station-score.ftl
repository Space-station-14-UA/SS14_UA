## MR. Construction terminal window (DESIGN.md 5.3).
mr-station-score-window-title = Термінал будівництва
mr-station-score-refresh = Оновити
mr-station-score-no-station = Термінал не підключений до станції з підрахунком балів.
mr-station-score-tab-current = Поточне
mr-station-score-tab-choice = Вибір
mr-station-score-tab-rooms = Кімнати
mr-station-score-tab-log = Журнал
mr-station-score-tab-help = Довідка
mr-station-score-page-title = [font size=16][bold]{$title}[/bold][/font]
mr-station-score-side-score = [color=gray]Бал станції[/color]
    {""}[font size=18][bold]{$score}[/bold][/font]
mr-station-score-side-next = [color=gray]наступна сходинка: {$milestone}[/color]
mr-station-score-side-done = [color=gray]усі сходинки пройдено[/color]

## MR. Tab "current".
mr-station-score-call-choice = [font size=14][bold][color=gold]Доступний вибір нагороди![/color][/bold][/font] Відкрийте вкладку «Вибір».
mr-station-score-call-reward = [font size=14][bold][color=gold]Нагорода готова![/bold][/color][/font] Її можна отримати на вкладці «Вибір».
mr-station-score-call-open = Відкрити вкладку «Вибір»
mr-station-score-goal = [font size=14][bold]Наберіть {$milestone} балів, щоб відкрити сходинку «{$name}».[/bold][/font]
mr-station-score-current = [color=gray]Бал станції:[/color] [font size=24][bold]{$score}[/bold][/font]
mr-station-score-start-tooltip = Бал рахується від станції на початку раунду: її вартість {$start} уже віднята.
mr-station-score-negative = [color=#E07A5F][bold]Бал від'ємний:[/bold] станція коштує менше, ніж на початку раунду. Відремонтуйте зламане й приберіть.[/color]
mr-station-score-next-milestone = До {$milestone} балів залишилося {$remaining}.
mr-station-score-all-milestones = [color=gold]Усі сходинки пройдено![/color]
mr-station-score-direction = Напрямок: [bold]{$direction}[/bold]
mr-station-score-no-direction = [color=gray]Напрямок ще не обрано.[/color]
mr-station-score-tasks-header = [bold]Завдання[/bold] [color=gray](натисніть на завдання, щоб побачити умови)[/color]
mr-station-score-tasks-header-done = [bold]Завдання[/bold]
mr-station-score-tasks-none = [color=gray]Зараз завдань немає. Нові з'являться разом із нагородою, яку обере командування. А поки набирайте бали до наступної сходинки.[/color]
mr-station-score-mark-done = [color=#4CAF50]■[/color]
mr-station-score-mark-todo = [color=#9A9A9A]□[/color]
mr-station-score-mark-advice = [color=#4FB7E0]●[/color]
mr-station-score-arrow-open = ↓
mr-station-score-arrow-closed = →
mr-station-score-task-head = {$mark} {$name} [color=gray]{$arrow}[/color]
mr-station-score-task-description = [color=#C8C8C8]{$text}[/color]
mr-station-score-task-advice-note = [color=gray]Це порада: термінал не може її перевірити.[/color]
mr-station-score-condition = {$mark} {$text}
mr-station-score-yes = так
mr-station-score-no = ні
mr-station-score-bonus-header = [bold]Бонус напрямку[/bold]
mr-station-score-bonus-line = {$name}: +{$value}{$cap ->
    [0] {""}
   *[other] {" "}з {$capText}
} ({$count})
mr-station-score-points-header = [bold]Що дає бали[/bold]
mr-station-score-points-text = • Прибирайте сміття й калюжі: бруд забирає бали в кімнат.
    • Відновлюйте й добудовуйте підлогу, стіни й двері.
    • Ставте обладнання в закриті кімнати: кімната за призначенням коштує більше.
    • Дбайте про світло, живлення й придатне для дихання повітря в кімнатах.
    • Перша мета: приберіть станцію до 100 балів.
mr-station-score-help-header = [bold]Як грати[/bold]
mr-station-score-help-text = 1. Будуйте й прибирайте станцію: термінал сам рахує бали.
    2. Виконуйте завдання вище: вони показують, що дає бали зараз.
    3. На кожній сходинці командування обирає одну нагороду на вкладці «Вибір».
    4. На 1 000 балах командування обирає напрямок розвитку станції.
    5. Нагороди з'являються біля зеленої точки нагород, гроші йдуть на рахунок карго.

## MR. Hint tasks: names, descriptions (DESIGN.md 5.3).
mr-hint-clean = Приберіть сміття, щоб досягти першої сходинки
mr-hint-clean-desc = Сміття й калюжі забирають бали в кімнат, тож прибирання саме по собі веде до першої сходинки. Викиньте сміття в смітник чи утилізатор, витріть калюжі шваброю.
mr-hint-first-room = Збудуйте першу нову закриту кімнату
mr-hint-first-room-desc = Збудуйте закриту кімнату хоча б із 12 плиток: підлога, стіни й двері. Проведіть світло й живлення, щоб вона давала більше балів.
mr-hint-three-rooms = Збудуйте 3 нові закриті кімнати
mr-hint-three-rooms-desc = Кожна нова закрита кімната хоча б із 9 плиток приносить бали.
mr-hint-rooms-power = Проведіть у нові кімнати світло й живлення
mr-hint-rooms-power-desc = У темній кімнаті бал нижчий. Поставте лампи й підключіть кімнати до мережі.
mr-hint-equip-rooms = Обладнайте кімнати за призначенням
mr-hint-equip-rooms-desc = Медпункт, науковий блок і склад карго з потрібним обладнанням коштують у кілька разів більше. Що бракує, видно на вкладці «Кімнати й журнал».
mr-hint-corridors = З'єднайте кімнати освітленими коридорами
mr-hint-corridors-desc = Зручні світлі коридори між кімнатами допомагають екіпажу й готують станцію до розширення.
mr-hint-living-room = Збудуйте житлову кімнату
mr-hint-living-room-desc = Гуртожиток: закрита кімната з ліжками й меблями для відпочинку екіпажу.
mr-hint-discuss = Обговоріть напрямок із командуванням
mr-hint-discuss-desc = На 1 000 балах станція обере один напрямок розвитку на весь раунд: розважальний, інженерний або аграрний.
mr-hint-choose-direction = Оберіть напрямок на терміналі
mr-hint-choose-direction-desc = Командування обирає напрямок на вкладці «Вибір», коли станція набере 1 000 балів.
mr-hint-build-room = Збудуйте кімнату «{$room}»
mr-hint-build-room-desc = Збудуйте закриту кімнату з живленням, поставте в ній станційний маяк «{$room}» і все обладнання зі списку. Одного маячка недостатньо: рахується лише те, що стоїть у цій кімнаті.
mr-hint-build-room-advice = Збудуйте закриту кімнату для «{$room}». Термінал поки не вміє розпізнати таку кімнату.

## MR. Hint task conditions: $current of $needed.
mr-hint-line-trash = прибрано сміття: {$current} з {$needed}
mr-hint-line-puddles = калюж у кімнатах немає
mr-hint-line-room-tiles = закрита ділянка: {$current} з {$needed} плиток
mr-hint-line-room-door = є двері
mr-hint-line-room-light = є світло
mr-hint-line-room-power = є живлення
mr-hint-line-rooms = нових закритих кімнат від {$name} плиток: {$current} з {$needed}
mr-hint-line-rooms-door = з них із дверима: {$current} з {$needed}
mr-hint-line-rooms-light = з них зі світлом: {$current} з {$needed}
mr-hint-line-rooms-power = з них із живленням: {$current} з {$needed}
mr-hint-line-room-beacon = маячок «{$name}» у закритій кімнаті з живленням
mr-hint-line-room-lights = ламп, що світять: {$current} з {$needed}
mr-hint-line-room-type = кімнату «{$name}» збудовано
mr-hint-line-room-type-count = кімнат «{$name}»: {$current} з {$needed}
mr-hint-line-items = {$name}: {$current} з {$needed}
mr-hint-line-direction = напрямок обрано
## MR. Tasks of chosen rewards: they stay until done. Items count when placed after the choice, away from the reward point.
mr-hint-task-cutter = Поставте плиткоріз
mr-hint-task-cutter-desc = Розгорніть пакунок плиткоріза мультитулом там, де він стоятиме, і робіть плитку для підлоги.
mr-hint-task-bookshelves = Поставте книжкові шафи
mr-hint-task-bookshelves-desc = Поставте дві книжкові шафи для довідників, щоб екіпаж міг їх знайти.
mr-hint-task-two-rooms = Збудуйте дві нові закриті кімнати
mr-hint-task-two-rooms-desc = З нових матеріалів збудуйте дві закриті кімнати хоча б по 9 плиток.
mr-hint-task-corridors = Облаштуйте коридори
mr-hint-task-corridors-desc = Поставте торгові автомати й рослини в горщиках у коридорах, подалі від точки нагород.
mr-hint-task-emergency = Підготуйте станцію до аварій
mr-hint-task-emergency-desc = Розставте вогнегасники (або шафки для них) і аварійні лампи по станції.
mr-hint-task-fortify = Укріпте стіни станції
mr-hint-task-fortify-desc = Поставте 30 укріплених стін: так станція витримає більше.
mr-hint-task-firelocks = Поставте протипожежні двері
mr-hint-task-firelocks-desc = Протипожежні двері закривають секцію, коли там пожежа чи розгерметизація.
mr-hint-task-anchor = Поставте якір станції
mr-hint-task-anchor-desc = Зберіть якір станції й підключіть до живлення: він тримає станцію на місці.
mr-hint-task-substations = Під'єднайте підстанції
mr-hint-task-substations-desc = Розгорніть обидві підстанції з нагороди й під'єднайте до мережі: разом зі стартовою їх має бути три.
mr-hint-task-watering = Облаштуйте полив
mr-hint-task-watering-desc = Розгорніть бак для води й автомат із добривами біля грядок.
mr-hint-item-cutter = плиткоріз
mr-hint-item-wall-reinforced = укріплених стін
mr-hint-item-bookshelf = книжкових шаф
mr-hint-item-vending = торгових автоматів
mr-hint-item-plant = рослин у горщиках
mr-hint-item-extinguisher = вогнегасників або шафок для них
mr-hint-item-emergency-light = аварійних ламп
mr-hint-item-firelock = протипожежних дверей
mr-hint-item-anchor = якір станції
mr-hint-item-water-tank = великий бак для води
mr-hint-item-nutri = автомат із добривами
mr-hint-item-janitor-closet = шафка прибиральника
mr-hint-item-water-canister = бак із водою
mr-hint-item-med-bed = медичних ліжок
mr-hint-item-table = столів
mr-hint-item-medkit = аптечок
mr-hint-item-science-machine = наукових машин (консоль аналізу, сканер артефактів, сервер, консоль досліджень)
mr-hint-item-science-machine-station = усіх чотирьох наукових машин на станції
mr-hint-item-gun-safe = сейфів для зброї
mr-hint-item-soda = диспенсер газованих напоїв
mr-hint-item-booze = диспенсер алкогольних напоїв
mr-hint-item-booze-vend = автомат з алкоголем
mr-hint-item-bar-table = дерев'яних столів або барних стійок
mr-hint-item-bar-stool = барних стільців
mr-hint-item-chair = стільців
mr-hint-item-microwave = мікрохвильовка
mr-hint-item-grinder = подрібнювачів
mr-hint-item-grill = електрогрилів
mr-hint-item-recycler = переробник
mr-hint-item-conveyor = конвеєрів
mr-hint-item-lever = важіль
mr-hint-item-clothes-vend = автоматів з одягом (одяг, теплий одяг, ТеатрМат)
mr-hint-item-games-vend = автомат з іграми
mr-hint-item-altar = вівтар
mr-hint-item-morgue = камера моргу
mr-hint-item-crematorium = крематорій
mr-hint-item-chapel-vend = автомат капелана
mr-hint-item-bench = лавок
mr-hint-item-wood-bench = дерев'яних лавок
mr-hint-item-dice = гральних кубиків
mr-hint-item-gold = золотих злитків
mr-hint-item-vend = торгових автоматів
mr-hint-item-vapor = каністра водяної пари
mr-hint-item-heater = обігрівачів
mr-hint-item-mass-media = консоль журналіста
mr-hint-item-coffee-vend = автомат гарячих напоїв
mr-hint-item-autolathe = автолат
mr-hint-item-protolathe = протолат
mr-hint-item-imprinter = принтер плат
mr-hint-item-production = виробнича машина (автолат, протолат або принтер плат)
mr-hint-item-igniter = запальник
mr-hint-item-pipe = секцій труб
mr-hint-item-gas-filter = газових фільтрів
mr-hint-item-gas-pump = газова помпа
mr-hint-item-ame-controller = контролер АМЕ
mr-hint-item-ame-shielding = секцій АМЕ
mr-hint-item-solar-console = пульт керування сонячними панелями
mr-hint-item-smes = СМЕС
mr-hint-item-crate = ящиків
mr-hint-item-rack = стелажів
mr-hint-item-teg-center = центр ТЕГ
mr-hint-item-teg-circulator = циркуляторів ТЕГ
mr-hint-item-pacman = генераторів ПАКМАН
mr-hint-item-plasma-crate = ящик плазми
mr-hint-item-telecom = телекомунікаційних серверів
mr-hint-item-fence = секцій огорожі
mr-hint-item-animal = тварин
mr-hint-item-bird = птахів
mr-hint-item-chicken = курей
mr-hint-item-liquid = бочок або баків для рідини
mr-hint-item-meat-spike = м'ясний гак
mr-hint-item-biomass = переробник біомаси
mr-hint-item-freezer = морозильних шаф
mr-hint-item-freezer-crate = морозильна камера
mr-hint-item-chem-master = ХімМайстер
mr-hint-item-chem-dispenser = хімічний диспенсер
mr-hint-item-chem-locker = шафка хіміка
mr-hint-item-biofab = біофабрикатор
mr-hint-item-biogen = біогенератор
mr-hint-item-counter = дерев'яних прилавків
mr-hint-item-any-counter = прилавок
mr-hint-item-hydro-tray = гідропонічних лотків
mr-hint-item-seed-vend = автомат з насінням
mr-hint-item-seeds-exotic = ящик екзотичного насіння
mr-hint-item-seeds-medicinal = ящик медичного насіння
mr-hint-item-water-tank-big = великий бак для води
mr-hint-item-seed-extractor = екстрактор насіння
mr-hint-item-airlock-shuttle = стикувальних шлюзів
mr-hint-item-substation = підстанцій
mr-hint-item-solar-panel = сонячних панелей

## MR. Tab "choice".
mr-station-score-reward = [color=gold][bold]Нагорода готова![/bold][/color] {$details}
mr-station-score-reward-money = {$money} кредитів
mr-station-score-reward-crates = ящиків: {$crates}
mr-station-score-claim = Отримати нагороду
mr-station-score-choose-header = [font size=14][bold][color=gold]Оберіть напрямок розвитку станції[/color][/bold][/font]
mr-station-score-options-header = [font size=14][bold][color=gold]Сходинка «{$name}»: оберіть одну нагороду[/color][/bold][/font]
mr-station-score-options-mix = [font size=14][bold][color=gold]Випадкова нагорода на {$threshold} балах: оберіть одну[/color][/bold][/font]
mr-station-score-options-note = [color=gray]Обрати можна лише одну нагороду. Невибрані можуть повернутися на наступних сходинках.[/color]
mr-station-score-preview-header = [font size=14][bold]Наступна сходинка «{$name}»[/bold][/font] [color=gray]відкриється на {$milestone} балах[/color]
mr-station-score-preview-money = Гарантовано: {$money} кредитів на рахунок карго.
mr-station-score-preview-nothing = [color=gray]Вибору на цій сходинці немає.[/color]
mr-station-score-preview-options = [bold]Нагороди на вибір[/bold] [color=gray](перегляд)[/color]
mr-station-score-preview-directions = [bold]Напрямки на вибір[/bold] [color=gray](перегляд)[/color]
mr-station-score-locked = Відкриється на {$milestone} балах
mr-station-score-card-name = [font size=13][bold]{$name}[/bold][/font]
mr-station-score-card-description = [color=#C8C8C8]{$text}[/color]
mr-station-score-card-contents = [color=gray]Склад:[/color]
mr-station-score-card-item = • {$name} × {$count}
mr-station-score-card-money = [color=gold]{$money} кредитів[/color] на рахунок карго
mr-station-score-card-pick = Обрати
mr-station-score-card-locked = [color=gray]{$text}[/color]
mr-station-score-contents-flatpack = {$name} (у пакунку)

## MR. Tab "rooms and log".
mr-station-score-rooms-header = [bold]Кімнати, які бачить термінал[/bold]
mr-station-score-rooms-none = [color=gray]Поки немає.[/color]
mr-station-score-room = {$name} [color=gray]×{$multiplier}[/color]: {$score} балів {$source}
mr-station-score-room-by-beacon = [color=#4FB7E0](за маячком)[/color]
mr-station-score-room-by-equipment = [color=gray](за обладнанням)[/color]
mr-station-score-beacon-unknown = [color=#E07A5F]Маячок «{$text}»: текст не збігається з жодною кімнатою.[/color]
mr-station-score-beacon-loose = [color=#E07A5F]Маячок «{$text}» не закріплений: закріпіть його гайковим ключем.[/color]
mr-station-score-beacon-conflict = [color=#E07A5F]Маячки називають різні кімнати ({$text}): не рахується жодна. Залиште один.[/color]
mr-station-score-beacon-small = [color=#E07A5F]Маячок «{$text}»: кімната замала, потрібно хоча б {$min} плиток.[/color]
mr-station-score-beacon-power = [color=#E07A5F]Маячок «{$text}»: у кімнаті немає живлення (світла чи увімкненої машини).[/color]
mr-station-score-beacon-equipment = [color=#E07A5F]Маячок «{$text}»: самого маячка мало, бонус кімнати буде, коли поставите обладнання. Бракує: {$missing}.[/color]
mr-station-score-beacon-missing-item = {$name} ({$have} з {$need})
mr-station-score-beacon-missing-lights = ламп, що світять ({$have} з {$need})
mr-station-score-room-unnamed = Приміщення ({$tiles} плиток)
mr-station-score-room-decor = [color=#7FD17F]предмети +{$percent}%[/color]
mr-station-score-room-trash = [color=#E07A5F]сміття −{$percent}%[/color]
mr-station-score-room-puddles = [color=#E07A5F]калюжі −{$percent}%[/color]
mr-station-score-room-dark = [color=#E07A5F]темно −{$percent}%[/color]
mr-station-score-room-air = [color=#7FD17F]повітря +{$percent}%[/color]
mr-station-score-room-bad-air = [color=#E07A5F]повітря непридатне: немає бонусу[/color]
mr-station-score-room-row = [bold]{$name}[/bold] [color=gray]{$score} балів · ×{$multiplier}[/color]
mr-room-legend-header = [color=gray]Наведіть мишу на іконку біля кімнати, щоб побачити, скільки вона додає чи забирає.[/color]
mr-room-legend-light = світло
mr-room-legend-dirt = бруд
mr-room-legend-fill = заповненість
mr-room-legend-size = розмір
mr-room-legend-air = повітря
mr-room-legend-type = як упізнано
mr-room-legend-hint = [color=gray]Червоне забирає бали, помаранчеве можна покращити, зелене й жовте додає.[/color]
mr-room-icon-light-verydark = Дуже темно: жодної лампи, потрібно {$needed}. Кімната втрачає {$percent}% балів.
mr-room-icon-light-dark = Темно: ламп {$lights} з {$needed} потрібних. Кімната втрачає {$percent}% балів.
mr-room-icon-light-normal = Світла достатньо: ламп {$lights} з {$needed}. Поставте {$bright} ламп, і кімната отримає +{$bonus}%.
mr-room-icon-light-bright = Яскраво освітлено: ламп {$lights}. Кімната отримує +{$percent}%.
mr-room-icon-dirt = Брудно. Сміття: {$trash} шт., −{$trashPercent}%. Калюжі: {$puddles}, −{$puddlePercent}%.
mr-room-icon-fill-empty = Порожньо: різних речей немає. Поставте хоча б {$needed} різних речей (меблі, автомати, інструменти), і кімната отримає до +{$max}%.
mr-room-icon-fill-partial = Заповнено частково: різних речей {$things} з {$needed}. Зараз +{$percent}%, можна до +{$max}%.
mr-room-icon-fill-full = Заповнено: кімната отримує +{$percent}%.
mr-room-icon-size-big = Завелика кімната: {$tiles} плиток. Плитки понад {$max} майже не дають балів, краще розділіть її стінами.
mr-room-icon-size-small = Замала для кімнати «{$type}»: {$tiles} з {$min} плиток. Бонус кімнати не діє, поки її не розширите.
mr-room-icon-air-good = Придатне повітря: кімната отримує +{$percent}%.
mr-room-icon-air-bad = Повітря непридатне для дихання: бонус +{$max}% не діє. Перевірте тиск, кисень і температуру.
mr-room-icon-type-beacon = Кімнату впізнано за маячком: «{$text}».
mr-room-icon-type-equipment = Кімнату впізнано за обладнанням.
mr-station-score-history-header = [bold]Журнал виборів[/bold]
mr-station-score-history-empty = [color=gray]Ще нічого не обрано.[/color]
mr-station-score-history-row-head = [color=gray]{$time} · {$kind} · {$threshold} балів[/color]
mr-station-score-history-row-name = [bold][color={$color}]{$name}[/color][/bold] [color=gray]обрав: {$who}[/color]
mr-station-score-history-direction = напрямок
mr-station-score-history-subdirection = гілка
mr-station-score-history-option = нагорода

## MR. Room types.
mr-room-type-bar = Бар
mr-room-type-workshop = Майстерня
mr-room-type-hydroponics = Гідропоніка
mr-room-type-kitchen = Кухня
mr-room-type-arcade = Ігрова зала
mr-room-type-power = Енергетичний вузол
mr-room-type-telecom = Вузол зв'язку
mr-room-type-bioprocessing = Біопереробка
mr-room-type-medbay = Медпункт
mr-room-type-chemistry = Хімічна лабораторія
mr-room-type-science = Науковий блок
mr-room-type-cargo = Склад карго
mr-room-type-dorm = Гуртожиток
mr-room-type-vault = Сховище
mr-room-type-farm = Ферма
mr-room-type-cold-storage = Холодний склад
mr-room-type-library = Бібліотека
mr-room-type-chapel = Каплиця
mr-room-type-theater = Театр
mr-room-type-salvage = Утилізаційний цех
mr-room-type-warehouse = Склад
mr-room-type-bridge = Місток
mr-room-type-office = Кабінет
mr-room-type-security = Пост охорони
mr-room-type-brig = Бріг
mr-room-type-courtroom = Зала суду
mr-room-type-morgue = Морг
mr-room-type-surgery = Операційна
mr-room-type-cryo = Кріокамера
mr-room-type-robotics = Робототехніка
mr-room-type-ai = Ядро штучного інтелекту
mr-room-type-docking = Стикувальний відсік
mr-room-type-cafe = Кафе
mr-room-type-casino = Казино
mr-room-type-nightclub = Нічний клуб
mr-room-type-gym = Спортзал
mr-room-type-sauna = Сауна
mr-room-type-arrivals = Розширене прибуття
mr-room-type-newsroom = Редакція
mr-room-type-recycling = Переробка сміття
mr-room-type-janitor = Прибиральня
mr-room-type-docks = Ремонтні доки
mr-room-type-atmos = Атмосферний відділ
mr-room-type-engine = Машинне відділення
mr-room-type-armory = Зброярня
mr-room-type-pen = Загін
mr-room-type-coop = Курник
mr-room-type-kiosk = Кіоск продукції
mr-room-type-dairy = Молочарня
mr-room-type-cheese = Сироварня
mr-room-type-butcher = М'ясний цех
mr-room-type-egg-farm = Яйцеферма
mr-room-type-seed-store = Склад насіння
mr-room-type-flower-kiosk = Квітковий кіоск
mr-room-type-vegetables = Овочевий цех
mr-room-type-greenhouse = Теплиця
mr-room-type-selection = Селекційна лабораторія
mr-room-type-harvest = Переробка врожаю
mr-room-type-biofab = Біофабрикатор

## MR. Room equipment (what a room type needs).
mr-room-equipment-booze-dispenser = роздавач алкоголю
mr-room-equipment-soda-dispenser = роздавач газованки
mr-room-equipment-counter = прилавок
mr-room-equipment-autolathe = автолат
mr-room-equipment-table = стіл
mr-room-equipment-hydro-tray = гідропонний лоток
mr-room-equipment-seed-extractor = екстрактор насіння
mr-room-equipment-microwave = мікрохвильовка
mr-room-equipment-grinder = подрібнювач
mr-room-equipment-arcade = ігровий автомат
mr-room-equipment-smes = накопичувач енергії
mr-room-equipment-substation = підстанція
mr-room-equipment-telecom-server = телекомунікаційний сервер
mr-room-equipment-biogenerator = біогенератор
mr-room-equipment-bar-machine = роздавач напоїв або автомат з алкоголем
mr-room-equipment-bar-stool = барний стілець
mr-room-equipment-bed = ліжко
mr-room-equipment-stasis-bed = стазисне ліжко
mr-room-equipment-chem-dispenser = хімічний роздавач
mr-room-equipment-chem-master = ХімМастер 4000
mr-room-equipment-protolathe = протолат
mr-room-equipment-circuit-imprinter = принтер плат
mr-room-equipment-conveyor = конвеєр
mr-room-equipment-lever = важіль
mr-room-equipment-dorm-furniture = комод, шафа або стіл
mr-room-equipment-safe = сейф
mr-room-equipment-fence = дерев'яна огорожа
mr-room-equipment-freezer = морозильна шафа
mr-room-equipment-meat-spike = м'ясний гак
mr-room-equipment-bookshelf = книжкова шафа
mr-room-equipment-wooden-chair = дерев'яний стілець
mr-room-equipment-altar = вівтар або орган
mr-room-equipment-big-instrument = великий інструмент (піаніно, орган тощо)
mr-room-equipment-seat = місце для глядача
mr-room-equipment-recycler = переробник

## MR. Room categories (recognized by content).
mr-room-category-bar = Бар
mr-room-category-kitchen = Кухня
mr-room-category-botany = Ботаніка
mr-room-category-medbay = Медпункт
mr-room-category-chemistry = Хімічна лабораторія
mr-room-category-surgery = Операційна
mr-room-category-engineering = Інженерний відділ
mr-room-category-rnd = Науково-дослідна лабораторія
mr-room-category-telecoms = Телекомунікації
mr-room-category-power-bank = Енергоблок
mr-room-category-cargo = Карго
mr-room-category-library = Бібліотека
mr-room-category-chapel = Каплиця
mr-room-category-vault = Сховище
mr-room-category-salvage = Утилізаційний цех
mr-room-category-armory = Арсенал
mr-room-category-atmospherics = Атмосферний відділ
mr-room-category-morgue = Морг

## MR. Room complexes.
mr-room-complex-entertainment = Розважальний комплекс
mr-room-complex-engineering = Інженерний комплекс
mr-room-complex-livestock = Скотарський комплекс
mr-room-complex-crops = Рослинницький комплекс

## MR. Directions.
mr-direction-entertainment = Розважальна станція
mr-direction-entertainment-desc = Бари, кухня, сцена й відпочинок для екіпажу та гостей.
mr-direction-engineering = Інженерна станція
mr-direction-engineering-desc = Майстерні, енергетика, ремонт і будівництво.
mr-direction-agrarian = Аграрна станція
mr-direction-agrarian-desc = Гідропоніка, вирощування й переробка врожаю.
mr-direction-agrarian-livestock = Скотарство
mr-direction-agrarian-livestock-desc = Кури, корова, загони й ферма. Вибір остаточний: рослинництво закриється.
mr-direction-agrarian-crops = Рослинництво
mr-direction-agrarian-crops-desc = Лотки, насіння, обігрівач і теплиці. Вибір остаточний: скотарство закриється.

## MR. Passive bonuses of directions.
mr-bonus-wood = Дерево: підлога в кімнатах і дерев'яні речі
mr-bonus-power = Типи генерації енергії, що працюють
mr-bonus-cold = Холодильники й холодні склади
mr-power-type-solar = сонячні панелі
mr-power-type-portable = портативні генератори
mr-power-type-ame = двигун антиматерії
mr-power-type-teg = термоелектричний генератор
mr-power-type-singularity = колектори радіації
mr-power-type-tesla = котушки Тесли
mr-power-type-jrpacman = генератор J.R.P.A.C.M.A.N.
mr-power-type-rtg = РІТЕГи
mr-power-type-generator = звичайні й настінні генератори
mr-power-type-other = інші генератори
mr-station-score-start-mismatch = Велике будівництво: вартість станції на старті {$value}, а в налаштуваннях записано {$constant}. Бал гравців буде зсунутий. Ділянки станції (плиток): {$grids}. Перевірте мапу або оновіть startScore (команда mrstationvalue).
