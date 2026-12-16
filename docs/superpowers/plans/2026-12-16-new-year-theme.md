# New Year Theme Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Временно оформить бота MAX и мини-приложение CollegeLMS под Новый год, с флагом включения по умолчанию.

**Architecture:** Один флаг конфигурации на приложение и централизованные хелперы украшений. Бот: `HolidayTheme` (чистые функции) + `MaxBotOptions.NewYearTheme`. Мини-приложение: `lib/holiday-theme.ts` + `NewYearDecor` и CSS-анимации на существующих токенах. Никаких изменений структуры экранов.

**Tech Stack:** .NET 10 / xUnit, Next.js 14 App Router / Tailwind v4 / MaxUI.

**Spec:** `docs/superpowers/specs/2026-12-16-new-year-theme-design.md`

## Global Constraints

- Тема включена по умолчанию: бот `NewYearTheme = true`, фронт `NEXT_PUBLIC_NEW_YEAR_THEME !== "false"`.
- Только существующие токены цвета из `app/globals.css`; дизайн-гейт должен быть зелёным.
- Не трогать чужие незакоммиченные файлы в рабочем дереве.
- Русские тексты и комментарии.
- `CancellationToken ct` на всех async-методах; `Result<T>` и `AsNoTracking()` по конвенциям репозитория.

## Review Focus

- Тексты бота без темы должны остаться байт-в-байт прежними (старые тесты).
- MAX поддерживает markdown ограниченно: только `*жирный*`, без HTML-тегов.
- `prefers-reduced-motion`: снегопад не должен анимироваться.
- Эмодзи не должны попадать внутрь `*...*` так, чтобы ломать жирный заголовок.
- Snowfall overlay не должен перехватывать клики.

---

### Task 1: Флаг темы и хелпер бота

**Files:**
- Create: `CollegeLMS.MaxBot/Services/HolidayTheme.cs`
- Modify: `CollegeLMS.MaxBot/MaxBotOptions.cs`
- Test: `CollegeLMS.MaxBot.Tests/HolidayThemeTests.cs`

**Interfaces:**
- Produces: `HolidayTheme.Title(string title, bool enabled) -> string`,
  `HolidayTheme.Greeting(bool enabled) -> string`,
  `HolidayTheme.Prefix(string line, bool enabled) -> string`,
  `MaxBotOptions.NewYearTheme : bool` (default `true`).

- [ ] **Step 1: Failing test**

```csharp
[Fact]
public void Title_Enabled_Decorates()
    => Assert.Equal("🎄 Главное меню ❄️", HolidayTheme.Title("Главное меню", enabled: true));

[Fact]
public void Title_Disabled_ReturnsOriginal()
    => Assert.Equal("Главное меню", HolidayTheme.Title("Главное меню", enabled: false));

[Fact]
public void Greeting_Enabled_HasWish()
    => Assert.Contains("С наступающим Новым годом", HolidayTheme.Greeting(enabled: true));

[Fact]
public void Greeting_Disabled_IsEmpty()
    => Assert.Equal("", HolidayTheme.Greeting(enabled: false));

[Fact]
public void Prefix_Enabled_PrependsTree()
    => Assert.Equal("🎄 📋 Понедельник", HolidayTheme.Prefix("📋 Понедельник", enabled: true));

[Fact]
public void Options_ThemeEnabledByDefault()
    => Assert.True(new MaxBotOptions().NewYearTheme);
```

- [ ] **Step 2: Run и убедиться, что FAIL** (`dotnet test CollegeLMS.slnx --filter FullyQualifiedName~HolidayTheme`)
- [ ] **Step 3: Реализовать `HolidayTheme` и свойство `NewYearTheme = true` в `MaxBotOptions`**
- [ ] **Step 4: Run тестов → PASS**
- [ ] **Step 5: Commit** `feat(maxbot): add New Year theme flag and decorations helper`

### Task 2: Экраны бота

**Files:**
- Modify: `CollegeLMS.MaxBot/Bot/MaxBotService.cs`
- Modify: `CollegeLMS.MaxBot/Services/BotScreens.cs`
- Modify: `CollegeLMS.MaxBot/Services/MiniAppButtons.cs`
- Test: `CollegeLMS.MaxBot.Tests/BotScreensTests.cs`, `MiniAppButtonsTests.cs`

**Interfaces:**
- Consumes: Task 1 (`HolidayTheme`, `MaxBotOptions.NewYearTheme`).

- [ ] **Step 1: Тесты** — disabled-вариант сохраняет старый текст; enabled-вариант содержит 🎄/❄️ и «С наступающим Новым годом» в приветствии.
- [ ] **Step 2: Run → FAIL**
- [ ] **Step 3: Украсить** `ShowWelcomeAsync`, `ShowMainMenuAsync`, `ShowSettingsAsync`, `ShowNotificationsAsync`, `StartSearchAsync`, `BotScreens.MainMenuWithSelection`, `MiniAppButtons.OpenSchedule` (читает `options.NewYearTheme`).
- [ ] **Step 4: Run → PASS**
- [ ] **Step 5: Commit** `feat(maxbot): decorate screens for New Year`

### Task 3: Форматтеры сообщений и уведомлялки

**Files:**
- Modify: `CollegeLMS.MaxBot/Services/MessageFormatter.cs`
- Modify: `CollegeLMS.MaxBot/Services/ScheduleNotifier.cs`, `PracticeNotifier.cs`, `ChangeNotifier.cs`
- Test: `CollegeLMS.MaxBot.Tests/MessageFormatterTests.cs`

**Interfaces:**
- Produces: `FormatDaySchedule(..., bool newYear = false)`, `FormatWeekSchedule(..., bool newYear = false)`,
  `FormatCorrectionDigest(..., bool newYear = false)`, `FormatPracticeStarted(..., bool newYear = false)`,
  `FormatPracticeFinished(..., bool newYear = false)`.

- [ ] **Step 1: Тесты** на префикс 🎄 в заголовках при `newYear: true` и отсутствие при `false`.
- [ ] **Step 2: Run → FAIL**
- [ ] **Step 3: Добавить параметр и украшения; передать флаг из `MaxBotOptions` в нотifiers** (ScheduleNotifier/PracticeNotifier получают `MaxBotOptions` в конструктор, как ChangeNotifier).
- [ ] **Step 4: Run → PASS**
- [ ] **Step 5: Commit** `feat(maxbot): decorate schedule digests for New Year`

### Task 4: Мини-приложение

**Files:**
- Create: `CollegeLMS.Next/lib/holiday-theme.ts`, `CollegeLMS.Next/components/max/NewYearDecor.tsx`
- Modify: `CollegeLMS.Next/components/max/MaxShell.tsx`, `ScheduleView.tsx`, `ChangesView.tsx`, `JournalView.tsx`, `ScheduleEmpty.tsx`, `CollegeLMS.Next/app/max/max.css`

**Interfaces:**
- Produces: `NEW_YEAR_THEME: boolean` из `@/lib/holiday-theme`.

- [ ] **Step 1: Флаг и компоненты** (снегопад, гирлянда, класс `max-app--newyear`).
- [ ] **Step 2: Шапки экранов** — 🎄 перед подписью контекста, ❄️ в пустом состоянии.
- [ ] **Step 3: CSS** на токенах + `prefers-reduced-motion`.
- [ ] **Step 4: Проверки** `npm run build` и `npm run check:design-system`.
- [ ] **Step 5: Commit** `feat(max): add New Year decorations to mini app`

### Task 5: Конфигурация и документация

**Files:**
- Modify: `docker-compose.yml`, `CollegeLMS.MaxBot/README.md`, `CollegeLMS.MaxBot/appsettings.json`

- [ ] **Step 1:** `MaxBot__NewYearTheme: ${NEW_YEAR_THEME:-true}` и build-arg `NEXT_PUBLIC_NEW_YEAR_THEME` для `collegelms-next`.
- [ ] **Step 2:** описать переменные в README.
- [ ] **Step 3: Финальные проверки** build/test/csharpier/design-system.
- [ ] **Step 4: Commit** `chore: wire New Year theme toggle`, merge в master и push.
