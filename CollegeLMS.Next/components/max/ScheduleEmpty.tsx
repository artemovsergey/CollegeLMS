"use client"

import { Typography } from "@maxhub/max-ui"
import { NEW_YEAR_THEME } from "@/lib/holiday-theme"

export default function ScheduleEmpty() {
  return (
    <div className="max-app__state">
      <Typography.Title>{NEW_YEAR_THEME ? "❄️ Пар нет" : "Пар нет"}</Typography.Title>
      <Typography.Body className="max-app__muted">
        {NEW_YEAR_THEME
          ? "На этот день занятий нет — можно отдыхать и ждать праздник"
          : "На этот день занятий нет"}
      </Typography.Body>
    </div>
  )
}