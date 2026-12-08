# syntax=docker/dockerfile:1

# Build context is the frontend/ folder:  docker build -t shop-web frontend

FROM node:24-alpine AS build
WORKDIR /app

# .npmrc carries legacy-peer-deps, which the install needs.
COPY package.json package-lock.json .npmrc ./
RUN npm ci

COPY . .
RUN npm run build


FROM nginxinc/nginx-unprivileged:stable-alpine AS final

# The official image fills in ${...} variables in /etc/nginx/templates at start, so the API address
# is set at run time, not baked in. Nginx's own $variables are left alone.
ENV API_UPSTREAM=api:8080

COPY nginx/default.conf.template /etc/nginx/templates/default.conf.template
COPY nginx/security-headers.conf /etc/nginx/snippets/security-headers.conf
COPY --from=build /app/dist /usr/share/nginx/html

EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=5s --retries=5 \
  CMD wget -q --spider http://127.0.0.1:8080/healthz || exit 1
