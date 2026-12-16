# Новогодняя тема для бота MAX и мини-приложения

**Дата:** 16.12.2026
**Ветка:** `feat/new-year-theme`

## Зачем

Пользователь попросил временно оформить интерфейс бота расписания в MAX под Новый год,
а затем распространил просьбу и на мини-приложение: «Оформляемый бота и мини-приложения
да делаем тему для нового года включаем её по умолчанию потом когда будет надо отключу её».

## Что делаем

Тема включается по умолчанию и отключается флагом без удаления кода:

- **Бот (C#):** `MaxBot:NewYearTheme` (env `MaxBot__NewYearTheme`), default `true`.
- **Мини-приложение (Next.js):** `NEXT_PUBLIC_NEW_YEAR_THEME`, default `true`
  (включается при любом значении, кроме `"false"`).

## Не делаем

- Автоматическое отключение по дате: пользователь выключит тему сам, когда понадобится.
- Новые цвета и шрифты: только эмодзи-украшения и существующие токены.
- Изменение структуры экранов и навигации.

## Дизайн

### Бот

Новый хелпер `Services/HolidayTheme.cs` с чистыми функциями (без состояния):

- `Title(title, enabled)` → `🎄 Главное меню ❄️`
- `Greeting(enabled)` → `🎅 С наступающим Новым годом!`
- `Prefix(line, enabled)` → `🎄 {line}` (для заголовков дайджестов и практик)

Украшаются: приветствие, главное меню (оба варианта), настройки, уведомления,
поиск, дневной/недельный дайджест, сводка изменений, уведомления о практике,
кнопка «Открыть расписание».

`MessageFormatter` получает необязательный параметр `bool newYear = false` в методах
дайджестов/изменений/практик; продакшн-вызовы передают `MaxBotOptions.NewYearTheme`,
тесты по умолчанию остаются в старой раскладке.

### Мини-приложение

- `lib/holiday-theme.ts` — флаг `NEW_YEAR_THEME`.
- `components/max/NewYearDecor.tsx` — снегопад из ❄ (aria-hidden, pointer-events: none).
- `MaxShell` добавляет класс `max-app--newyear`, снегопад и гирлянду над таб-баром.
- Шапки экранов расписания/изменений/журнала получают 🎄 перед подписью контекста.
- `ScheduleEmpty` получает ❄️.
- CSS в `app/max/max.css`: падение снежинок и гирлянда на существующих токенах,
  `prefers-reduced-motion: reduce` отключает анимацию.

### Инфраструктура

- `docker-compose.yml`: `MaxBot__NewYearTheme: ${NEW_YEAR_THEME:-true}`,
  build-arg `NEXT_PUBLIC_NEW_YEAR_THEME` для `collegelms-next`.
- Документация: README бота + описание переменных.

## Проверки

- `dotnet build CollegeLMS.slnx`
- `dotnet test CollegeLMS.slnx --filter FullyQualifiedName~MaxBot`
- `cd CollegeLMS.Next && npm run build`
- `cd CollegeLMS.Next && npm run check:design-system`
- `dotnet csharpier check .`
