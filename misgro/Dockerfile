# Compilación
FROM node:22-alpine AS compilacion
WORKDIR /app

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
# La dirección de la API queda fija al compilar
ARG NEXT_PUBLIC_API_URL
ENV NEXT_PUBLIC_API_URL=$NEXT_PUBLIC_API_URL
ARG NEXT_PUBLIC_FRONTEND_URL
ENV NEXT_PUBLIC_FRONTEND_URL=$NEXT_PUBLIC_FRONTEND_URL
RUN npm run build && npm prune --omit=dev

# Imagen final
FROM node:22-alpine AS final
WORKDIR /app
ENV NODE_ENV=production
COPY --from=compilacion /app/package.json ./
COPY --from=compilacion /app/node_modules ./node_modules
COPY --from=compilacion /app/.next ./.next
COPY --from=compilacion /app/public ./public
EXPOSE 3000
CMD ["npm", "start"]
