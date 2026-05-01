# Angular 21 Frontend Dockerfile
FROM node:20 AS build
WORKDIR /app
COPY . .
RUN npm install -g @angular/cli@21 && npm install && ng build --configuration=production

FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
CMD ["nginx", "-g", "daemon off;"]
