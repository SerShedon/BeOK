FROM node:22-alpine AS runtime
ENV HOST=0.0.0.0 \
    PORT=4173
WORKDIR /app

COPY --chown=node:node app.js index.html server.mjs styles.css ./

USER node
EXPOSE 4173
CMD ["node", "server.mjs"]
