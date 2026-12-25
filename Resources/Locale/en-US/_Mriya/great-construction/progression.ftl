mr-construction-announcer = Будівельне управління

## MR. Milestone names (DESIGN.md 5.3).
mr-milestone-order = Наведіть лад
mr-milestone-first-rooms = Перші кімнати
mr-milestone-links = Зв'язки
mr-milestone-direction = Напрямок
mr-construction-milestone-default = сходинка {$threshold} балів
mr-construction-milestone-mix = випадкова нагорода на {$threshold} балах

## MR. Round start help.
mr-construction-intro = Увага, екіпаже! Це режим «Велике будівництво»: розбудовуйте станцію, набирайте бали будівництва й отримуйте нагороди. Перша мета: приберіть станцію й наберіть 100 балів. Завдання й прогрес показує термінал будівництва на містку.
mr-construction-reminder = Нагадування Будівельного управління: перша сходинка ще не досягнута. Відкрийте термінал будівництва на містку, там є завдання, що приносять бали. Почніть із прибирання сміття й калюж.

## MR. Announcements.
mr-construction-announce-milestone = Сходинку «{$milestone}» досягнуто! Нагорода чекає на терміналі будівництва: командування може її отримати.
mr-construction-announce-options = Сходинку «{$milestone}» досягнуто! Доступний вибір нагороди: командування, оберіть одну нагороду на терміналі будівництва.
mr-construction-announce-mix = Станція росте й після останньої сходинки гілки! Доступний вибір нагороди: командування, оберіть на терміналі будівництва одну з випадкових нагород, яких ще не брали.
mr-construction-chat-choice = Доступний вибір нагороди: «{$milestone}». Відкрийте термінал будівництва.
mr-construction-announce-choose-direction = Командування, оберіть напрямок розвитку станції на терміналі будівництва.
mr-construction-announce-fork = Гілка розвитку розходиться! Командування, оберіть на терміналі будівництва, як рухатися далі.
mr-construction-announce-branch-finished = Напрямок «{$direction}» завершено! Командування, оберіть наступний напрямок на терміналі будівництва.
mr-construction-announce-all-done = Усі сходинки будівництва пройдено. Чудова робота! Командування може завершити раунд: викличте евакуаційний шатл із консолі зв'язку.
mr-construction-announce-direction = Обрано напрямок «{$direction}». {$money ->
    [0] Ресурси доставлено до точки нагород.
   *[other] Аванс {$moneyText} кредитів зараховано на рахунок карго, ресурси доставлено до точки нагород.
}
mr-construction-reward-claimed = Нагороду доставлено до точки нагород.
mr-construction-announce-option = Обрано нагороду «{$option}». {$money ->
    [0] Її доставлено до точки нагород.
   *[other] {$moneyText} кредитів зараховано на рахунок карго, ящики доставлено до точки нагород.
}
mr-construction-announce-mix-start = Усі сходинки гілки «{$direction}» пройдено! Далі кожні {$step} балів командування отримуватиме вибір із нагород гілки, яких ще не брали.
mr-construction-announce-mix-empty = Усі нагороди гілки вже отримано. Чудова робота! Командування може завершити раунд: викличте евакуаційний шатл із консолі зв'язку.
mr-construction-mix-who = випадкова нагорода
mr-construction-choose-denied = Потрібен доступ командування.

## MR. Event log.
mr-construction-log-milestone = Сходинку {$threshold} досягнуто{$money ->
    [0] .
   *[other] : {$moneyText} кредитів чекають на терміналі.
}
mr-construction-log-direction = Обрано напрямок «{$direction}» ({$user}){$money ->
    [0] .
   *[other] , аванс {$moneyText} кредитів.
}
mr-construction-log-branch-milestone = Сходинку гілки {$threshold} досягнуто.
mr-construction-log-reward-claimed = Нагороду сходинки {$threshold} отримав {$user}: {$moneyText} кредитів, ящиків: {$count}.
mr-construction-log-option = Сходинка {$threshold}: {$user} обрав нагороду «{$option}» ({$moneyText} кредитів).
mr-construction-log-offer-empty = Сходинка {$threshold}: усі нагороди цієї сходинки вже отримано, вибору немає.
mr-construction-log-mix-empty = Нагород гілки більше немає: випадкові нагороди закінчилися.
mr-construction-log-branch-finished = Напрямок «{$direction}» завершено.
mr-construction-log-all-done = Усі сходинки пройдено.

## MR. Admin commands.
cmd-mrsetscore-desc = Встановлює бал станції для перевірки режиму «Велике будівництво».
cmd-mrsetscore-help = Використання: mrsetscore <бал | clear>
cmd-mrsetscore-hint = <бал | clear>
cmd-mrsetscore-invalid = Бал має бути числом або словом «clear».
cmd-mrsetscore-done = {$station}: бал тепер {$score}.
cmd-mrconstructionlog-desc = Показує журнал подій режиму «Велике будівництво».
cmd-mrconstructionlog-help = Використання: mrconstructionlog
cmd-mrconstructionlog-header = {$station}, бал {$score}:
cmd-mrconstruction-no-station = Немає станції з підрахунком балів.
cmd-mrconstructionlog-snapshots = Бал у часі:
cmd-mrsetmilestone-desc = Встановлює бал станції рівно на поріг сходинки з указаним номером (1 означає першу), щоб перевірити нагороди й розвилки.
cmd-mrsetmilestone-help = Використання: mrsetmilestone <номер сходинки>
cmd-mrsetmilestone-hint = <номер сходинки, 1 означає першу>
cmd-mrsetmilestone-range = Номер сходинки має бути від 1 до {$max}.
cmd-mrchoosedirection-desc = Обирає напрямок, який зараз пропонує термінал будівництва (без перевірки доступу).
cmd-mrchoosedirection-help = Використання: mrchoosedirection <id напрямку>
cmd-mrchoosedirection-hint = <id напрямку>
cmd-mrchoosedirection-not-offered = Цей напрямок зараз не пропонується. Пропонуються: {$offered}
cmd-mrchoosedirection-done = Обрано напрямок {$direction}.
cmd-mrpickoption-desc = Обирає нагороду, що чекає на терміналі (без перевірки доступу).
cmd-mrpickoption-help = Використання: mrpickoption <id нагороди>
cmd-mrpickoption-hint = <id нагороди>
cmd-mrpickoption-not-offered = Такої нагороди зараз немає. Пропонуються: {$offered}
cmd-mrpickoption-done = Обрано нагороду {$option}.
cmd-mrnextmilestone-desc = Встановлює бал станції рівно на наступну ціль: сходинку, сходинку гілки або наступну випадкову нагороду.
cmd-mrnextmilestone-help = Використання: mrnextmilestone
cmd-mrnextmilestone-none = Наступної цілі немає: усе пройдено.
cmd-mrconstructionpool-desc = Показує нагороди поточної гілки: що взято, що чекає на терміналі, що закрито.
cmd-mrconstructionpool-help = Використання: mrconstructionpool
cmd-mrconstructionpool-header = {$station}:
cmd-mrconstructionpool-branch = Гілка «{$branch}», випадкових нагород видано: {$mix}{$done ->
    [1] , нагород більше немає.
   *[other] .
}
cmd-mrconstructionpool-row =   [{$status ->
    [taken] взято
    [locked] закрито (спершу потрібна перша кімната)
    [waiting] чекає на терміналі
   *[other] вільна
}] {$id}: {$name}, {$money} кредитів
cmd-mrconstructionpool-no-branch = Гілку ще не обрано.
cmd-mrconstructionpool-taken = Отримані нагороди: {$list}
cmd-mrconstructionpool-offer = Вибір {$number} (сходинка {$threshold}{$mix ->
    [1] , випадкова нагорода
   *[other] {""}
}): {$list}
cmd-mrconstructionpool-closed = Закриті напрямки: {$list}
cmd-mrscorerooms-desc = Показує кожну кімнату станції: її бал і штрафи за сміття, калюжі й темряву, бонус за повітря, а також стартову вартість станції.
cmd-mrscorerooms-help = Використання: mrscorerooms
cmd-mrscorerooms-station = {$station}: бал {$score}, стартова вартість {$start}.
cmd-mrscorerooms-room = ({$x}, {$y}) плиток: {$tiles}, бал {$score}, тип {$type} ({$source}), маячок {$beacon}, сміття −{$trash}%, калюжі −{$puddles}%, темрява −{$dark}%, повітря +{$air}%

## MR. Round summary.
mr-construction-summary-header = [bold][color=gold]Велике будівництво: {$station}[/color][/bold]
    Фінальний бал: [bold]{$score}[/bold]. Сходинок: {$reached} з {$total}. Шлях: {$path}.
mr-construction-summary-no-direction = напрямок не обрано
mr-construction-summary-chart = Бал у часі:
mr-construction-summary-row =   {$time} {$bar} {$score}
mr-construction-summary-row-up =   {$time} {$bar} {$score} [color=green](+{$change})[/color]
mr-construction-summary-row-down =   {$time} {$bar} {$score} [color=red](−{$change})[/color]
mr-construction-summary-events = Події:
cmd-mrhints-desc = Показує завдання-підказки наступної сходинки так, як їх бачить термінал будівництва.
cmd-mrhints-help = Використання: mrhints
cmd-mrhints-header = {$station}: бал {$score}, мета «{$milestone}», сміття зараз {$trash}, на старті {$start}.
cmd-mrhints-task =   [{$done}] {$name}
cmd-mrhints-line =       [{$done}] {$text}
cmd-mrstationvalue-desc = Показує розраховану вартість станції без віднімання стартової. Нею оновлюють startScore у налаштуваннях після зміни мапи, цін чи множників.
cmd-mrstationvalue-help = Використання: mrstationvalue
cmd-mrstationvalue-line = {$station}: вартість зараз {$value}, стартова в налаштуваннях {$constant}, бал {$score}.

## MR. Check below zero (DESIGN.md 4.2).
mr-construction-inspection-warning = Будівельне управління зафіксувало: персонал пошкодив надане обладнання станції, і вона коштує менше, ніж на початку раунду. У вас {$minutes} хвилин, щоб відновити станцію, інакше прилетить перевірка.
mr-construction-inspection-cancelled = Станцію відновлено. Перевірку Будівельного управління скасовано, дякуємо за роботу.
mr-construction-inspection-arrived = Час на відновлення вийшов. На станцію прибуває перевірка Будівельного управління: рішення щодо командування буде ухвалено найближчим часом.
mr-construction-inspection-admin = Велике будівництво: на станцію {$station} прибула перевірка, бал {$score}. Рішення за вами. Штраф з рахунку карго: mrfine <сума> [причина]. Допомога: mraid <кредити> [предмети...]. Звільнення командування й завершення раунду: mrdismisscommand [причина]. Стан: mrinspection.
mr-construction-inspection-default-reason = пошкодження наданого обладнання станції
mr-construction-inspection-fine = За результатами перевірки станцію оштрафовано на {$money} кредитів з рахунку карго. Причина: {$reason}.
mr-construction-inspection-aid = За результатами перевірки станція отримує пільгову допомогу{$money ->
    [0] {""}
   *[other] : {$moneyText} кредитів на рахунок карго
}{$count ->
    [0] .
   *[other] , ресурси доставлено до точки нагород.
}
mr-construction-inspection-dismissed = За результатами перевірки командування станції звільнено. Причина: {$reason}. Будівництво завершено.
mr-construction-log-inspection-warning = Бал {$score} нижче нуля: попередження, {$minutes} хвилин на відновлення.
mr-construction-log-inspection-cancelled = Станцію відновлено, перевірку скасовано.
mr-construction-log-inspection-arrived = Перевірка прибула, бал {$score}. Адмінів сповіщено.
mr-construction-log-inspection-fine = Перевірка: штраф {$money} кредитів.
mr-construction-log-inspection-aid = Перевірка: допомога {$money} кредитів, предметів: {$count}.
mr-construction-log-inspection-dismissed = Перевірка: командування звільнено, раунд завершено.

cmd-mrinspection-desc = Показує стан перевірки при від'ємному балі: скільки хвилин бал нижче нуля і коли прилетить перевірка.
cmd-mrinspection-help = Використання: mrinspection
cmd-mrinspection-line = {$station}: бал {$score}. {$negative ->
    [-1] Бал не від'ємний.
   *[other] Бал нижче нуля {$negative} хв.
} {$due ->
    [-1] {$came ->
        [1] Перевірка вже прибула.
       *[other] Перевірки не очікується.
    }
   *[other] Перевірка прилетить через {$due} хв.
}
cmd-mrfine-desc = Штрафує станцію «Великого будівництва» з рахунку карго й оголошує це екіпажу.
cmd-mrfine-help = Використання: mrfine <сума> [причина]
cmd-mrfine-invalid = Сума має бути додатним цілим числом.
cmd-mrfine-done = {$station}: штраф {$money} кредитів.
cmd-mraid-desc = Дає станції «Великого будівництва» пільгову допомогу: кредити на рахунок карго й предмети до точки нагород.
cmd-mraid-help = Використання: mraid <кредити> [id предмета...]
cmd-mraid-hint-money = <кредити>
cmd-mraid-hint-item = [id предмета]
cmd-mraid-invalid = Кредити мають бути цілим числом від 0.
cmd-mraid-unknown = Немає такого предмета: {$id}
cmd-mraid-done = {$station}: допомогу видано.
cmd-mrdismisscommand-desc = Звільняє командування станції «Великого будівництва» й завершує раунд.
cmd-mrdismisscommand-help = Використання: mrdismisscommand [причина]
