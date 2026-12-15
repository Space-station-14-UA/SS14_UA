mr-construction-announcer = Будівельне управління
mr-construction-announce-milestone = Станція набрала {$threshold} балів будівництва! Нагороду доставлено до точки нагород.
mr-construction-announce-milestone-money = Станція набрала {$threshold} балів будівництва! На рахунок карго зараховано {$money} кредитів, нагороду доставлено до точки нагород.
mr-construction-announce-choose-direction = Командування, оберіть напрямок розвитку станції на терміналі будівництва.
mr-construction-announce-fork = Гілка розвитку розходиться! Командування, оберіть на терміналі будівництва, як рухатися далі.
mr-construction-announce-branch-finished = Напрямок «{$direction}» завершено! Командування, оберіть наступний напрямок на терміналі будівництва.
mr-construction-announce-all-done = Усі напрямки розвитку завершено. Чудова робота!
mr-construction-announce-direction = Обрано напрямок: {$direction}. {$money ->
    [0] Нові завдання з'явилися на терміналі будівництва.
   *[other] Аванс {$money} кредитів зараховано, ресурси доставлено. Нові завдання з'явилися на терміналі будівництва.
}
mr-construction-choose-denied = Потрібен доступ командування.

mr-construction-log-milestone = Сходинка {$threshold}: нагорода видана ({$money} кредитів).
mr-construction-log-direction = Обрано напрямок «{$direction}» ({$user}), аванс {$money} кредитів.
mr-construction-log-branch-finished = Напрямок «{$direction}» завершено.
mr-construction-log-all-done = Усі напрямки завершено.

cmd-mrsetscore-desc = Встановлює бал станції для тестування режиму «Велике будівництво».
cmd-mrsetscore-help = Використання: mrsetscore <бал | clear>
cmd-mrsetscore-hint = <бал | clear>
cmd-mrsetscore-invalid = Бал має бути числом або «clear».
cmd-mrsetscore-done = {$station}: бал тепер {$score}.
cmd-mrconstructionlog-desc = Показує журнал подій режиму «Велике будівництво».
cmd-mrconstructionlog-help = Використання: mrconstructionlog
cmd-mrconstructionlog-header = {$station}, бал {$score}:
cmd-mrconstruction-no-station = Немає станції з підрахунком балів.
