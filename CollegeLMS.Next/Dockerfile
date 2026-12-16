FROM node:22-alpine AS base

FROM base AS development
WORKDIR /app
EXPOSE 3000
ENV NODE_ENV=development
ENV CHOKIDAR_USEPOLLING=true
ENV WATCHPACK_POLLING=true
COPY package.json package-lock.json* ./
RUN npm ci
CMD ["npm", "run", "dev"]

FROM base AS deps
WORKDIR /app
RUN npm config set fetch-timeout 600000 && \
    npm config set fetch-retries 5
COPY package.json package-lock.json* ./
RUN --mount=type=cache,id=npm,sharing=locked,target=/root/.npm \
    npm ci

FROM base AS builder
ARG NEXT_PUBLIC_API_URL
ENV NEXT_PUBLIC_API_URL=$NEXT_PUBLIC_API_URL
# Новогодняя тема: false выключает украшения (по умолчанию включена).
ARG NEXT_PUBLIC_NEW_YEAR_THEME
ENV NEXT_PUBLIC_NEW_YEAR_THEME=$NEXT_PUBLIC_NEW_YEAR_THEME
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
RUN --mount=type=cache,id=next,sharing=locked,target=/app/.next/cache \
    npm run build

FROM base AS runner
WORKDIR /app
ENV NODE_ENV=production
ENV NEXT_SHARP_PATH=/app/node_modules/sharp
RUN addgroup --system --gid 1001 nodejs && \
    adduser --system --uid 1001 nextjs
COPY --from=builder /app/public ./public
RUN mkdir .next && chown nextjs:nodejs .next
COPY --from=builder --chown=nextjs:nodejs /app/.next/standalone ./
COPY --from=builder --chown=nextjs:nodejs /app/.next/static ./.next/static
RUN npm install sharp
USER nextjs
EXPOSE 3000
ENV PORT=3000
CMD ["node", "server.js"]
