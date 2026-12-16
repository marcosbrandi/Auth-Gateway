FROM postgres:17-alpine

USER root

RUN apk add --no-cache curl

WORKDIR /validation
