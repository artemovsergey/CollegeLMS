const BULBS = Array.from({ length: 16 }, (_, index) => index)

/**
 * Лампочки гирлянды вокруг текущей пары. Позиции, цвета и фазы мерцания
 * заданы в max.css по nth-child, поэтому каждая лампочка переливается
 * независимо от соседних.
 */
export default function GarlandBulbs() {
  return (
    <span className="max-garland" aria-hidden="true">
      {BULBS.map((bulb) => (
        <span key={bulb} className="max-garland__bulb" />
      ))}
    </span>
  )
}
