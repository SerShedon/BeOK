const API_ROOT = "/api/energy-events";

async function send(path, options = {}) {
  let response;
  try {
    response = await fetch(path, {
      ...options,
      headers: {
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...options.headers,
      },
    });
  } catch {
    throw new Error("Не удалось связаться с сервером. Проверьте, запущено ли приложение.");
  }

  if (!response.ok) {
    let message = `Сервер вернул ошибку ${response.status}.`;
    try {
      const problem = await response.json();
      const details = Object.values(problem.errors ?? {}).flat();
      message = details.join(" ") || problem.title || message;
    } catch {
      // Use the generic HTTP error when the response has no problem details.
    }
    throw new Error(message);
  }

  if (response.status === 204) return null;
  return response.json();
}

export function loadEnergyEvents() {
  return send(API_ROOT);
}

export function createEnergyEvent(event) {
  return send(API_ROOT, {
    method: "POST",
    body: JSON.stringify({
      kind: event.kind,
      type: event.type,
      context: event.context,
      impact: event.impact,
      effort: event.effort,
    }),
  });
}

export function deleteEnergyEvent(id) {
  return send(`${API_ROOT}/${encodeURIComponent(id)}`, { method: "DELETE" });
}
