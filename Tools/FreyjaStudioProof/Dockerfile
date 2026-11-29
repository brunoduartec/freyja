FROM node:22.16.0-bookworm-slim@sha256:048ed02c5fd52e86fda6fbd2f6a76cf0d4492fd6c6fee9e2c463ed5108da0e34 AS dependencies

WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci --omit=dev
ENV NODE_ENV=production

FROM dependencies AS studio
RUN apt-get update \
    && apt-get install --no-install-recommends -y chromium=156.0.8078.114-1~deb12u1 chromium-common=156.0.8078.114-1~deb12u1 \
    && rm -rf /var/lib/apt/lists/* \
    && chown -R node:node /app
COPY --chown=node:node . .
ENV STUDIO_CHROME_PATH=/usr/bin/chromium
USER node
EXPOSE 8009
CMD ["node", "server.mjs"]

FROM dependencies AS mcp
COPY --chown=node:node . .
USER node
CMD ["node", "mcp-server.mjs"]
