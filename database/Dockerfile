FROM golang:1.27.3 AS tools-build
WORKDIR /src
RUN git clone https://github.com/mongodb/mongo-tools.git tools  && cd tools && git checkout 4720c1144fc36b0959a30c2dc8a22eb88435f11e  && go get golang.org/x/net@v0.62.0  && mkdir /tools  && for tool in bsondump mongodump mongoexport mongofiles mongoimport mongorestore mongostat mongotop; do       CGO_ENABLED=0 go build -mod=mod -o "/tools/$tool" "./$tool/main";     done
RUN git clone https://github.com/tianon/gosu.git /src/gosu  && cd /src/gosu && git checkout 6456aaa0f3c854d199d0f037f068eb97515b7513  && CGO_ENABLED=0 go build -o /tools/gosu .

FROM node:24.15.0 AS yaml-build
RUN npm install --prefix /opt/fixed --ignore-scripts js-yaml@3.15.2

FROM mongo:8.0
RUN apt-get update && apt-get upgrade -y && rm -rf /var/lib/apt/lists/*
COPY --from=tools-build /tools/bsondump /tools/mongodump /tools/mongoexport /tools/mongofiles /tools/mongoimport /tools/mongorestore /tools/mongostat /tools/mongotop /usr/bin/
COPY --from=tools-build /tools/gosu /usr/local/bin/gosu
COPY --from=yaml-build /opt/fixed/node_modules/ /opt/
COPY init.js /docker-entrypoint-initdb.d/init.js
COPY seed-test-data.js /docker-entrypoint-initdb.d/seed-test-data.js
