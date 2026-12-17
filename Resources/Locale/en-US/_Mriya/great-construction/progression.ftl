mr-construction-announcer = Будівельне управління
mr-construction-announce-milestone = Станція набрала {$threshold} балів будівництва! Нагорода чекає на терміналі будівництва: командування може її отримати.
mr-construction-announce-choose-direction = Командування, оберіть напрямок розвитку станції на терміналі будівництва.
mr-construction-announce-fork = Гілка розвитку розходиться! Командування, оберіть на терміналі будівництва, як рухатися далі.
mr-construction-announce-branch-finished = Напрямок «{$direction}» завершено! Командування, оберіть наступний напрямок на терміналі будівництва.
mr-construction-announce-all-done = Усі сходинки будівництва пройдено. Чудова робота! Командування може завершити раунд, викликавши евакуаційний шатл з консолі зв'язку.
mr-construction-announce-direction = Обрано напрямок: {$direction}. {$money ->
    [0] Ресурси доставлено до точки нагород. Нові завдання з'являться на терміналі будівництва.
   *[other] Аванс {$money} кредитів зараховано, ресурси доставлено. Нові завдання з'явилися на терміналі будівництва.
}
mr-construction-reward-claimed = Нагороду доставлено до точки нагород.
mr-construction-announce-options = Нова сходинка напрямку! Командування, оберіть нагороду на терміналі будівництва.
mr-construction-announce-option = Обрано нагороду «{$option}». Її доставлено до точки нагород.
mr-construction-choose-denied = Потрібен доступ командування.

mr-construction-log-milestone = Сходинка {$threshold}: {$money} кредитів чекають на терміналі.
mr-construction-log-direction = Обрано напрямок «{$direction}» ({$user}){$money ->
    [0] .
   *[other] , аванс {$money} кредитів.
}
mr-construction-log-branch-milestone = Сходинка {$threshold} напрямку: нових завдань-кімнат {$rooms}, вибір нагороди.
mr-construction-log-reward-claimed = Нагороду сходинки {$threshold} отримав {$user}: {$money} кредитів, ящиків {$count}.
mr-construction-log-option = Сходинка {$threshold}: {$user} обрав нагороду «{$option}».
mr-construction-log-branch-finished = Напрямок «{$direction}» завершено.
mr-construction-log-all-done = Усі сходинки пройдено.

cmd-mrsetscore-desc = Встановлює бал станції для тестування режиму «Велике будівництво».
cmd-mrsetscore-help = Використання: mrsetscore <бал | clear>
cmd-mrsetscore-hint = <бал | clear>
cmd-mrsetscore-invalid = Бал має бути числом або «clear».
cmd-mrsetscore-done = {$station}: бал тепер {$score}.
cmd-mrconstructionlog-desc = Показує журнал подій режиму «Велике будівництво».
cmd-mrconstructionlog-help = Використання: mrconstructionlog
cmd-mrconstructionlog-header = {$station}, бал {$score}:
cmd-mrconstruction-no-station = Немає станції з підрахунком балів.
cmd-mrconstructionlog-snapshots = Бал у часі:
cmd-mrsetmilestone-desc = Встановлює бал станції рівно на поріг сходинки N (1 — перша), щоб перевірити нагороди й розвилки.
cmd-mrsetmilestone-help = Використання: mrsetmilestone <номер сходинки>
cmd-mrsetmilestone-hint = <номер сходинки, 1 — перша>
cmd-mrsetmilestone-range = Номер сходинки має бути від 1 до {$max}.
cmd-mrchoosedirection-desc = Обирає напрямок, який зараз пропонується на терміналі будівництва (без перевірки доступу).
cmd-mrchoosedirection-help = Використання: mrchoosedirection <id напрямку>
cmd-mrchoosedirection-hint = <id напрямку>
cmd-mrchoosedirection-not-offered = Цей напрямок зараз не пропонується. Пропонуються: {$offered}
cmd-mrchoosedirection-done = Обрано напрямок {$direction}.

mr-construction-summary-header = [bold][color=gold]Велике будівництво: {$station}[/color][/bold]
    Фінальний бал: [bold]{$score}[/bold]. Сходинок: {$reached} з {$total}. Шлях: {$path}.
mr-construction-summary-no-direction = напрямок не обрано
mr-construction-summary-chart = Бал у часі:
mr-construction-summary-row =   {$time} {$bar} {$score}
mr-construction-summary-row-up =   {$time} {$bar} {$score} [color=green](+{$change})[/color]
mr-construction-summary-row-down =   {$time} {$bar} {$score} [color=red](−{$change})[/color]
mr-construction-summary-events = Події:
cmd-mrpickoption-desc = Обирає варіант нагороди сходинки напрямку, що чекає на терміналі (без перевірки доступу).
cmd-mrpickoption-help = Використання: mrpickoption <id варіанта>
cmd-mrpickoption-hint = <id варіанта>
cmd-mrpickoption-not-offered = Такого варіанта зараз немає. Пропонуються: {$offered}
cmd-mrpickoption-done = Обрано варіант {$option}.
