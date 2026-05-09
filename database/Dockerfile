# MongoDB 8.0 Dockerfile
FROM mongo:8.0

COPY init.js /docker-entrypoint-initdb.d/init.js
COPY seed-test-data.js /docker-entrypoint-initdb.d/seed-test-data.js
