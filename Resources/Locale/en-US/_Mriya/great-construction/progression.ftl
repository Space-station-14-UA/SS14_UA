mr-construction-announcer = Будівельне управління
mr-construction-announce-milestone = Станція набрала {$threshold} балів будівництва! Нагорода чекає на терміналі будівництва: командування може її отримати.
mr-construction-announce-choose-direction = Командування, оберіть напрямок розвитку станції на терміналі будівництва.
mr-construction-announce-fork = Гілка розвитку розходиться! Командування, оберіть на терміналі будівництва, як рухатися далі.
mr-construction-announce-branch-finished = Напрямок «{$direction}» завершено! Командування, оберіть наступний напрямок на терміналі будівництва.
mr-construction-announce-all-done = Усі сходинки будівництва пройдено. Чудова робота! Командування може завершити будівництво на терміналі будівництва.
mr-construction-announce-direction = Обрано напрямок: {$direction}. {$money ->
    [0] Ресурси доставлено до точки нагород. Нові завдання з'являться на терміналі будівництва.
   *[other] Аванс {$money} кредитів зараховано, ресурси доставлено. Нові завдання з'явилися на терміналі будівництва.
}
mr-construction-reward-claimed = Нагороду доставлено до точки нагород.
mr-construction-announce-end-started = Командування завершує будівництво. Раунд закінчиться через {$minutes} хв. Скасувати можна на терміналі будівництва.
mr-construction-announce-end-cancelled = Командування скасувало завершення будівництва. Роботи тривають!
mr-construction-choose-denied = Потрібен доступ командування.

mr-construction-log-milestone = Сходинка {$threshold}: нагорода видана ({$money} кредитів).
mr-construction-log-direction = Обрано напрямок «{$direction}» ({$user}){$money ->
    [0] .
   *[other] , аванс {$money} кредитів.
}
mr-construction-log-branch-milestone = Сходинка {$threshold} напрямку: видано ящиків {$count}, нових завдань-кімнат {$rooms}.
mr-construction-log-reward-claimed = Нагороду сходинки {$threshold} отримав {$user}: {$money} кредитів, ящиків {$count}.
mr-construction-log-end-started = {$user} почав завершення будівництва.
mr-construction-log-end-cancelled = {$user} скасував завершення будівництва.
mr-construction-log-end = Будівництво завершено, раунд закінчено.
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
