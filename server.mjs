import { createReadStream, existsSync, statSync } from "node:fs";
import { createServer, request as createRequest } from "node:http";
import path from "node:path";
import { fileURLToPath } from "node:url";

const root = path.dirname(fileURLToPath(import.meta.url));
const host = process.env.HOST ?? "127.0.0.1";
const port = Number.parseInt(process.env.PORT ?? "4173", 10);
const apiUrl = new URL(process.env.API_URL ?? "http://127.0.0.1:5080");
const contentTypes = {
  ".css": "text/css; charset=utf-8",
  ".html": "text/html; charset=utf-8",
  ".js": "text/javascript; charset=utf-8",
  ".mjs": "text/javascript; charset=utf-8",
};

createServer((request, response) => {
  const pathname = new URL(request.url, "http://localhost").pathname;
  if (pathname === "/api" || pathname.startsWith("/api/")) {
    if (!["GET", "POST", "DELETE"].includes(request.method)) {
      response.writeHead(405, { Allow: "GET, POST, DELETE" });
      response.end();
      return;
    }

    const upstream = createRequest(new URL(request.url, apiUrl), {
      method: request.method,
      headers: {
        ...request.headers,
        host: apiUrl.host,
        "accept-encoding": "identity",
        connection: "close",
      },
    }, (upstreamResponse) => {
      const headers = { ...upstreamResponse.headers };
      delete headers.connection;
      delete headers["transfer-encoding"];
      delete headers["content-encoding"];
      response.writeHead(upstreamResponse.statusCode ?? 502, headers);
      upstreamResponse.pipe(response);
    });
    upstream.on("error", () => {
      if (!response.headersSent) {
        response.writeHead(502, { "Content-Type": "application/problem+json; charset=utf-8" });
        response.end(JSON.stringify({ title: "Сервис журнала временно недоступен.", status: 502 }));
      } else {
        response.destroy();
      }
    });
    request.pipe(upstream);
    return;
  }

  if (request.method !== "GET" && request.method !== "HEAD") {
    response.writeHead(405, { Allow: "GET, HEAD" });
    response.end();
    return;
  }

  let staticPathname;
  try {
    staticPathname = decodeURIComponent(pathname);
  } catch {
    response.writeHead(400);
    response.end("Bad request");
    return;
  }

  const relativePath = staticPathname === "/" ? "index.html" : staticPathname.slice(1);
  const filePath = path.resolve(root, relativePath);
  const relativeToRoot = path.relative(root, filePath);
  if (relativeToRoot.startsWith("..") || path.isAbsolute(relativeToRoot)) {
    response.writeHead(403);
    response.end("Forbidden");
    return;
  }

  if (!existsSync(filePath) || !statSync(filePath).isFile()) {
    response.writeHead(404);
    response.end("Not found");
    return;
  }

  response.writeHead(200, {
    "Content-Type": contentTypes[path.extname(filePath)] ?? "application/octet-stream",
    "X-Content-Type-Options": "nosniff",
  });
  if (request.method === "HEAD") {
    response.end();
    return;
  }
  createReadStream(filePath).pipe(response);
}).listen(port, host, () => {
  console.log(`BeOK Energy Balance: http://${host}:${port}`);
});
