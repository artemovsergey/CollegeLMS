import { cn } from "@/lib/utils"

/**
 * Снежинка-спиннер на время новогодней темы.
 *
 * Вращается медленно (6с) и только при `prefers-reduced-motion: no-preference`:
 * при reduced motion остаётся статичной, но видимой.
 */
export function SnowflakeSpinner({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 24 24"
      aria-hidden="true"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.5"
      strokeLinecap="round"
      className={cn(
        "text-primary motion-safe:animate-[spin_6s_linear_infinite]",
        className,
      )}
    >
      {[0, 60, 120].map((angle) => (
        <g key={angle} transform={`rotate(${angle} 12 12)`}>
          <line x1="12" y1="2" x2="12" y2="22" />
          <path d="M12 5l-2-2M12 5l2-2M12 19l-2 2M12 19l2 2" />
          <path d="M12 9l-1.5-1.5M12 9l1.5-1.5M12 15l-1.5 1.5M12 15l1.5 1.5" />
        </g>
      ))}
    </svg>
  )
}
