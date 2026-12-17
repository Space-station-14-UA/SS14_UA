mr-station-score-window-title = Термінал будівництва
mr-station-score-refresh = Перерахувати
mr-station-score-no-station = Термінал не підключений до станції з підрахунком балів.
mr-station-score-current = [bold]Бал станції: {$score}[/bold]
mr-station-score-next-milestone = Наступна сходинка: {$milestone} (бракує {$remaining})
mr-station-score-all-milestones = Усі сходинки досягнуто.
mr-station-score-tiles = Тайлів: {$total}, у закритих приміщеннях: {$enclosed}
mr-station-score-hint-enclose = [color=yellow]{$count} тайлів не закриті стінами. Закрите приміщення дає ×{$multiplier}.[/color]
mr-station-score-rooms-header = [bold]Закриті приміщення ({$count}):[/bold]
mr-station-score-room-plain = Приміщення
mr-station-score-room = • {$name}: {$tiles} тайлів, {$score} балів, множник ×{$multiplier}
mr-station-score-room-almost =   Майже «{$type}», бракує:
mr-station-score-room-missing = {$unpowered ->
    [0]     – {$name}: {$found}/{$needed}
   *[other] – {$name}: {$found}/{$needed} (без живлення: {$unpowered})
}

mr-room-type-bar = Бар
mr-room-type-workshop = Майстерня
mr-room-type-hydroponics = Гідропоніка

mr-room-equipment-booze-dispenser = роздавач алкоголю
mr-room-equipment-soda-dispenser = роздавач газованки
mr-room-equipment-counter = прилавок
mr-room-equipment-autolathe = автолат
mr-room-equipment-table = стіл
mr-room-equipment-hydro-tray = гідропонний лоток
mr-room-equipment-seed-extractor = екстрактор насіння

mr-station-score-milestones = Сходинок досягнуто: {$reached} з {$total}
mr-station-score-direction = Напрямок: [bold]{$direction}[/bold]
mr-station-score-no-direction = Напрямок станції ще не обрано.
mr-station-score-choose-header = [bold][color=gold]Оберіть, як розвивати станцію далі[/color][/bold] (потрібен доступ командування):

mr-direction-entertainment = Розважальна станція
mr-direction-entertainment-desc = Бари, кухня, сцена й відпочинок для екіпажу та гостей.
mr-direction-engineering = Інженерна станція
mr-direction-engineering-desc = Майстерні, енергетика, ремонт і будівництво.
mr-direction-agrarian = Аграрна станція
mr-direction-agrarian-desc = Гідропоніка, вирощування й переробка врожаю.
mr-station-score-tasks-header = [bold]Завдання (кімнати з бонусом):[/bold]
mr-station-score-task =   ☐ {$room}: множник ×{$multiplier}
mr-station-score-task-built =   [color=green]☑ {$room}: множник ×{$multiplier}[/color]

mr-direction-entertainment-culture = Культура
mr-direction-entertainment-culture-desc = Бібліотека й каплиця: тиха частина розважальної станції.
mr-direction-entertainment-games = Ігри
mr-direction-entertainment-games-desc = Аркадний зал з ігровими автоматами.
mr-direction-agrarian-processing = Переробка
mr-direction-agrarian-processing-desc = Біогенератор і кухня: врожай стає їжею й ресурсами.
mr-direction-agrarian-farm = Ферма
mr-direction-agrarian-farm-desc = Загін для тварин і корми для них.
mr-direction-engineering-energy = Енергетична станція
mr-direction-engineering-energy-desc = Накопичувачі, підстанції та сонячні батареї. Живлення для сусідів.
mr-direction-engineering-comms = Ретрансляційна станція зв'язку
mr-direction-engineering-comms-desc = Телекомунікаційні сервери та маяки для зв'язку в секторі.

mr-room-type-kitchen = Кухня
mr-room-type-arcade = Ігрова зала
mr-room-type-power = Енергетичний вузол
mr-room-type-telecom = Вузол зв'язку
mr-room-type-bioprocessing = Біопереробка

mr-room-equipment-microwave = мікрохвильовка
mr-room-equipment-grinder = подрібнювач
mr-room-equipment-arcade = ігровий автомат
mr-room-equipment-smes = СМЕС
mr-room-equipment-substation = підстанція
mr-room-equipment-telecom-server = телекомунікаційний сервер
mr-room-equipment-biogenerator = біогенератор

mr-station-score-category-recognized =   За вмістом: [bold]{$category}[/bold]. Повнота {$completeness}% (треба ≥{$minCompleteness}%), чистота {$purity}% (треба ≥{$minPurity}%) → ×{$base} × {$c} × {$p} = ×{$multiplier}
mr-station-score-category-type-wins =   Кімната вже є «{$type}» за повним набором обладнання, це дає більше: ×{$multiplier}
mr-station-score-category-rejected =   [color=yellow]Не визнано як «{$category}»: {$reasons}[/color]
mr-station-score-category-too-small = замала ({$tiles} тайлів, треба ≥{$min})
mr-station-score-category-low-completeness = повнота {$value}% < {$min}%
mr-station-score-category-low-purity = чистота {$value}% < {$min}% (забагато речей інших кімнат)
mr-station-score-category-present =   Є: {$items}
mr-station-score-category-missing =   Додайте: {$items}
mr-station-score-category-item = {$name} {$found}/{$cap}
mr-station-score-category-item-unpowered = {$name} {$found}/{$cap} (без живлення: {$unpowered})
mr-station-score-category-others =   Домішки інших кімнат: {$items}
mr-station-score-category-share = {$category} {$share}%
mr-station-score-neighbour-bonus =   [color=green]Сусід через двері «{$category}»: +{$bonus}%[/color]
mr-station-score-neighbour-low-completeness =   Сусід через двері «{$category}»: бонусу +{$bonus}% немає, обом кімнатам треба повноту ≥{$min}%
mr-station-score-neighbour-no-power =   Сусід через двері «{$category}»: бонусу +{$bonus}% немає, одна з кімнат без живлення
mr-station-score-neighbour-total =   Бонус сусідства: +{$bonus}%
mr-station-score-neighbour-total-capped =   Бонус сусідства: +{$bonus}% (більше не можна)

mr-room-category-bar = Бар
mr-room-category-kitchen = Кухня
mr-room-category-botany = Ботаніка
mr-room-category-medbay = Медпункт
mr-room-category-chemistry = Хімлабораторія
mr-room-category-surgery = Операційна
mr-room-category-engineering = Інженерний відділ
mr-room-category-rnd = Лабораторія РНД
mr-room-category-telecoms = Телекомунікації
mr-room-category-power-bank = Енергоблок
mr-room-category-cargo = Карго
mr-room-category-library = Бібліотека
mr-room-category-chapel = Капличка
mr-room-category-vault = Сховище
mr-room-category-salvage = Утилізатори
mr-room-category-armory = Арсенал
mr-room-category-atmospherics = Атмосферний відділ
mr-room-category-morgue = Морг
