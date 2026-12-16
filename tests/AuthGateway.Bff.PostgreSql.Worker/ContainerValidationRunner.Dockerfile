FROM postgres:17-alpine

RUN apk add --no-cache curl

WORKDIR /validation
