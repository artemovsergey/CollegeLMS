/**
 * Новогоднее оформление мини-приложения MAX.
 *
 * Включено по умолчанию. Выключить: собрать фронтенд с
 * NEXT_PUBLIC_NEW_YEAR_THEME=false (см. docker-compose.yml).
 */
export const NEW_YEAR_THEME = process.env.NEXT_PUBLIC_NEW_YEAR_THEME !== "false"
