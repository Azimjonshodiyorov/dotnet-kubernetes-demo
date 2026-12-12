FROM node:22-alpine AS build
WORKDIR /app
COPY frontend/Demo.Angular/ .
RUN npm install --no-audit --no-fund && npm run build
FROM nginx:alpine
COPY --from=build /app/dist/demo/browser/ /usr/share/nginx/html/
COPY docker/nginx.conf /etc/nginx/conf.d/default.conf
