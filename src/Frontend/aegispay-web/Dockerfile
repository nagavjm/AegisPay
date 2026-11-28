FROM node:20-alpine AS build
WORKDIR /app
COPY src/Frontend/aegispay-web/package*.json ./
RUN npm ci
COPY src/Frontend/aegispay-web/ ./
RUN npm run build -- --configuration production

FROM nginxinc/nginx-unprivileged:1.27-alpine AS final
COPY src/Frontend/aegispay-web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/aegispay-web/browser /usr/share/nginx/html
EXPOSE 8080
USER 101
