const FLAKES = Array.from({ length: 10 }, (_, index) => index)

/**
 * Снегопад поверх интерфейса. Декоративный: скрыт от скринридеров и не
 * перехватывает касания. Анимация включается только при
 * prefers-reduced-motion: no-preference (см. max.css).
 */
export default function NewYearDecor() {
  return (
    <div className="max-newyear" aria-hidden="true">
      {FLAKES.map((flake) => (
        <span key={flake} className="max-newyear__flake">
          ❄
        </span>
      ))}
    </div>
  )
}
