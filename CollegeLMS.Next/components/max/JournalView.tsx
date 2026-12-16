"use client"

import { useCallback, useEffect, useMemo, useRef, useState } from "react"
import { useSearchParams } from "next/navigation"
import type { LucideIcon } from "lucide-react"
import {
  BookOpen,
  Plus,
  Minus,
  Repeat,
  ArrowRightLeft,
} from "lucide-react"
import {
  CellList,
  CellSimple,
  MaxUI,
  Spinner,
  Typography,
} from "@maxhub/max-ui"
import { fetchJournal } from "@/api/schedule"
import type { JournalResponse, JournalSubjectGroup } from "@/api/schedule"
import { useMaxContext } from "@/lib/max-context"
import { NEW_YEAR_THEME } from "@/lib/holiday-theme"
import { SnowflakeSpinner } from "@/components/SnowflakeSpinner"
import {
  duplicateJournalSubjects,
  formatPairs,
  journalCardKey,
  journalChipLabel,
  journalDateLabel,
  journalDateParts,
  parseJournalLink,
} from "@/lib/journal"
import { dayLabelFromInt } from "@/lib/max-lesson"
import ScheduleError from "@/components/max/ScheduleError"
import ScheduleEmpty from "@/components/max/ScheduleEmpty"

const CHANGE_BADGE: Record<
  string,
  { label: string; className: string; icon: LucideIcon }
> = {
  Add: { label: "Добавлено", className: "max-app__badge--add", icon: Plus },
  // Журнал — единственное место, где видна исходная операция, а не её
  // результат. Поэтому здесь «Замена» и «Перенос» называются своими словами,
  // тогда как в паре расписания и в боте это «Добавлено»: для читателя
  // расписания важно, что пара появилась. Иконка при этом общая с остальными
  // поверхностями, а цвет — из палитры miniapp, связанной с нашими токенами.
  Replace: { label: "Замена", className: "max-app__badge--replace", icon: Repeat },
  Move: { label: "Перенос", className: "max-app__badge--move", icon: ArrowRightLeft },
  Remove: { label: "Снято", className: "max-app__badge--remove", icon: Minus },
  SelfStudy: {
    label: "Сам.р.",
    className: "max-app__badge--selfstudy",
    icon: BookOpen,
  },
}

/**
 * Плитка даты занятия.
 *
 * Число дня — единственное, что в строке журнала действительно значимо:
 * список за месяц читается сверху вниз и именно по нему. Поэтому число
 * набрано крупно и основным цветом, а месяц уходит под него подписью.
 * День недели, номер недели и номера пар живут рядом в одну
 * второстепенную строку — их достаточно различить, а не выделять.
 */
function JournalDayTile({ date }: { date: string }) {
  const { day, month } = journalDateParts(date)
  return (
    <span className="max-app__journal-day">
      <span className="sr-only">{journalDateLabel(date)}</span>
      <span className="max-app__journal-day-num" aria-hidden>
        {day || "—"}
      </span>
      <span className="max-app__journal-day-month" aria-hidden>
        {month}
      </span>
    </span>
  )
}

function JournalBadges({ types }: { types: string[] }) {
  if (!types || types.length === 0) return null
  return (
    <span className="max-app__badges-row">
      {types.map((type) => {
        const meta = CHANGE_BADGE[type] ?? {
          label: type,
          className: "max-app__badge--replace",
          icon: BookOpen,
        }
        const Icon = meta.icon
        return (
          <span
            key={type}
            className={`max-app__badge ${meta.className}`}
          >
            <Icon size={12} aria-hidden /> {meta.label}
          </span>
        )
      })}
    </span>
  )
}

export default function JournalView() {
  const { isAuthed, profile, viewContext } = useMaxContext()
  const searchParams = useSearchParams()
  // Ссылка из расписания: пара = «группа + предмет», поэтому сразу открывается
  // нужная карточка, без выбора группы и предмета руками.
  const link = parseJournalLink(searchParams)
  const [journal, setJournal] = useState<JournalResponse | null>(null)
  // Полный список карточек без фильтра по группе — источник опций фильтра.
  const [allGroups, setAllGroups] = useState<JournalSubjectGroup[]>([])
  const [selectedGroupId, setSelectedGroupId] = useState(link.groupId ?? "")
  const [subjectKey, setSubjectKey] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  // Список групп нужен один раз: с фильтром сервер отдаёт только выбранную группу.
  const groupsRequestedRef = useRef(false)
  const duplicatedSubjects = useMemo(
    () => duplicateJournalSubjects(journal?.subjects ?? []),
    [journal],
  )

  // Ссылка с парой приходит из расписания, выбор — из этого же экрана.
  useEffect(() => {
    if (link.groupId) setSelectedGroupId(link.groupId)
  }, [link.groupId])

  const teacherId = link.teacherId ?? viewContext.teacherId

  const load = useCallback(async () => {
    if (!teacherId) {
      setLoading(false)
      return
    }
    setLoading(true)
    setError(null)
    try {
      const res = await fetchJournal(
        teacherId,
        undefined,
        selectedGroupId || undefined,
      )
      if (!res.isSuccess || !res.data) {
        throw new Error(res.errorMessage ?? "Не удалось загрузить журнал")
      }
      const data = res.data
      setJournal(data)
      // Опции фильтра по группе строим только по полному ответу.
      if (!selectedGroupId) {
        setAllGroups(data.subjects)
      } else if (!groupsRequestedRef.current) {
        groupsRequestedRef.current = true
        const full = await fetchJournal(teacherId)
        if (full.isSuccess && full.data) setAllGroups(full.data.subjects)
      }
      setSubjectKey((prev) => {
        const keys = data.subjects.map(journalCardKey)
        if (prev && keys.includes(prev)) return prev
        // Предмет из ссылки приоритетнее первого попавшегося: он и есть
        // карточка той пары, по которой пришли.
        const target = link.subject
          ? (link.groupId
              ? data.subjects.find(
                  (group) =>
                    group.groupId === link.groupId &&
                    group.subject === link.subject,
                )
              : data.subjects.find((group) => group.subject === link.subject))
          : null
        const targetKey = target ? journalCardKey(target) : null
        if (targetKey && keys.includes(targetKey)) return targetKey
        return keys[0] ?? null
      })
    } catch (err) {
      setError(err instanceof Error ? err.message : "Не удалось загрузить журнал")
    } finally {
      setLoading(false)
    }
  }, [teacherId, selectedGroupId, link.subject, link.groupId])

  useEffect(() => {
    void load()
  }, [load])

  const isTeacher = profile?.role === "Teacher"

  const groupOptions = (() => {
    const map = new Map<string, string>()
    allGroups.forEach((group) => {
      if (group.groupId) map.set(group.groupId, group.groupName)
    })
    return Array.from(map, ([id, name]) => ({ id, name }))
  })()

  const subjectGroup =
    journal?.subjects.find((group) => journalCardKey(group) === subjectKey) ?? null

  const items = subjectGroup
    ? [...subjectGroup.items].sort((a, b) =>
        a.week !== b.week
          ? a.week - b.week
          : a.dayOfWeek !== b.dayOfWeek
            ? a.dayOfWeek - b.dayOfWeek
            : (a.numberPairs[0] ?? 0) - (b.numberPairs[0] ?? 0),
      )
    : []

  if (!isAuthed || !isTeacher) {
    return (
      <MaxUI>
        <main className="max-app__page max-app__login-prompt">
          <BookOpen size={32} className="max-app__state-icon" aria-hidden />
          <Typography.Title>Журнал доступен преподавателю</Typography.Title>
          <Typography.Body className="max-app__muted">
            Журнал формируется из расписания занятий
          </Typography.Body>
        </main>
      </MaxUI>
    )
  }

  return (
    <MaxUI>
      <main className="max-app__page">
        <header className="max-app__page-title">
          <Typography.Body className="max-app__muted">
            {NEW_YEAR_THEME ? "🎄 " : ""}
            {journal?.teacherName ?? "Преподаватель"} · всего пар:{" "}
            {journal?.totalPairCount ?? 0}
          </Typography.Body>
        </header>

        {loading ? (
          <div className="max-app__state">
            {NEW_YEAR_THEME ? <SnowflakeSpinner className="size-6" /> : <Spinner size={24} />}
          </div>
        ) : error ? (
          <ScheduleError message={error} onRetry={() => void load()} />
        ) : !journal || journal.subjects.length === 0 ? (
          <ScheduleEmpty />
        ) : (
          <>
            {groupOptions.length > 0 && (
              <div
                className="max-app__chips"
                role="group"
                aria-label="Фильтр по группе"
              >
                <button
                  type="button"
                  aria-pressed={selectedGroupId === ""}
                  className={
                    selectedGroupId === ""
                      ? "max-app__chip max-app__chip--on"
                      : "max-app__chip"
                  }
                  onClick={() => setSelectedGroupId("")}
                >
                  Все группы
                </button>
                {groupOptions.map((group) => {
                  const active = group.id === selectedGroupId
                  return (
                    <button
                      key={group.id}
                      type="button"
                      aria-pressed={active}
                      className={
                        active
                          ? "max-app__chip max-app__chip--on"
                          : "max-app__chip"
                      }
                      onClick={() => setSelectedGroupId(group.id)}
                    >
                      {group.name}
                    </button>
                  )
                })}
              </div>
            )}

            <div
              className="max-app__chips"
              role="group"
              aria-label="Фильтр по предмету"
            >
              {journal.subjects.map((group) => {
                const key = journalCardKey(group)
                const active = key === subjectKey
                return (
                  <button
                    key={key}
                    type="button"
                    aria-pressed={active}
                    title={group.groupName}
                    className={
                      active
                        ? "max-app__chip max-app__chip--on"
                        : "max-app__chip"
                    }
                    onClick={() => setSubjectKey(key)}
                  >
                    {journalChipLabel(group, duplicatedSubjects)}
                    <span className="max-app__note">{group.pairCount}</span>
                  </button>
                )
              })}
            </div>

            {subjectGroup ? (
              <CellList
                mode="island"
                header={
                  <div className="max-app__page-title">
                    <span>
                      {subjectGroup.groupName} · {subjectGroup.subject}
                    </span>
                    <span className="max-app__note">
                      {subjectGroup.pairCount} пар по расписанию
                    </span>
                  </div>
                }
              >
                {items.map((entry) => (
                  <CellSimple
                    key={`${subjectGroup.subject}:${entry.week}:${entry.dayOfWeek}:${entry.numberPairs.join(",")}`}
                    separator
                    before={<JournalDayTile date={entry.date} />}
                    innerClassNames={{ title: "max-app__journal-meta" }}
                    title={`${dayLabelFromInt(entry.dayOfWeek)} · Неделя ${entry.week}`}
                    subtitle={<JournalBadges types={entry.changeTypes ?? []} />}
                    after={
                      <span className="max-app__journal-pairs">
                        {formatPairs(entry.numberPairs)}
                      </span>
                    }
                  />
                ))}
              </CellList>
            ) : null}
          </>
        )}
      </main>
    </MaxUI>
  )
}
