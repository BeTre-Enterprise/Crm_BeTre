FROM node:22-alpine AS build
WORKDIR /app

ARG NG_CONFIGURATION=hml
ARG API_PUBLIC_URL=https://api-crm-hml.betre.com.br
ARG OFFICIAL_SITE_URL=https://www.betre.com.br
ARG CAPTCHA_SITE_KEY=
ARG CAPTCHA_TEST_TOKEN=
ARG CONSENT_VERSION=betre-site-current

ENV API_PUBLIC_URL=$API_PUBLIC_URL \
    OFFICIAL_SITE_URL=$OFFICIAL_SITE_URL \
    CAPTCHA_SITE_KEY=$CAPTCHA_SITE_KEY \
    CAPTCHA_TEST_TOKEN=$CAPTCHA_TEST_TOKEN \
    CONSENT_VERSION=$CONSENT_VERSION

COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN node tools/inject-web-env.mjs
RUN npm run build -- --configuration=${NG_CONFIGURATION}

FROM nginx:1.29-alpine

RUN printf '%s\n' \
    'server {' \
    '    listen 80;' \
    '    server_name _;' \
    '    root /usr/share/nginx/html;' \
    '    index index.html;' \
    '    location / { try_files $uri $uri/ /index.html; }' \
    '}' > /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/betre-crm-web/browser /usr/share/nginx/html
EXPOSE 80
