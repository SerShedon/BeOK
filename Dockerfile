FROM node:22-alpine AS test
WORKDIR /app

COPY api.mjs app.js energy.mjs energy.test.mjs index.html server.mjs styles.css ./
RUN node --test energy.test.mjs

FROM node:22-alpine AS runtime
ENV HOST=0.0.0.0 \
    PORT=4173
WORKDIR /app

COPY --from=test --chown=node:node /app/api.mjs /app/app.js /app/energy.mjs /app/index.html /app/server.mjs /app/styles.css ./

USER node
EXPOSE 4173
CMD ["node", "server.mjs"]
