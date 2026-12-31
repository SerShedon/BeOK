import { getAccessToken } from "../auth/keycloak";
import type {
  ActionRating,
  AssessmentData,
  CreateCheckInPayload,
  CreateCheckInResponse,
  CreateEnergyEventPayload,
  EnergyEvent,
  EnergyInsights,
  RecoveryCheckIn,
  RecoveryPlan,
  ArchivedPlan,
  SaveRecoveryPlanPayload,
} from "./types";

const deviceZone = () => Intl.DateTimeFormat().resolvedOptions().timeZone;
const API_ENERGY_EVENTS = "/api/energy-events";
const API_ENERGY_INSIGHTS = "/api/energy-insights";
const API_RECOVERY_PLAN = "/api/recovery-plan";
const API_RECOVERY_CHECKINS = "/api/recovery-checkins";

async function authorizationHeader(forceRefresh: boolean): Promise<Record<string, string>> {
  const token = await getAccessToken(forceRefresh);
  return token ? { Authorization: `Bearer ${token}` } : {};
}

export async function send<T>(path: string, options: RequestInit = {}): Promise<T | null> {
  const request = async (forceRefresh = false): Promise<Response> =>
    fetch(path, {
      ...options,
      headers: {
        ...(options.body ? { "Content-Type": "application/json" } : {}),
        ...options.headers,
        ...(import.meta.env.MODE === "demo"
          ? { "X-Test-User": new URLSearchParams(location.search).get("profile") || "empty" }
          : {}),
        ...(await authorizationHeader(forceRefresh)),
      },
    });

  let response: Response;
  try {
    response = await request();
    // A token can expire between obtaining it and the request reaching the API:
    // refresh it once and retry before surfacing an authentication error.
    if (response.status === 401) {
      response = await request(true);
    }
  } catch {
    throw new Error("Не удалось связаться с сервером. Проверьте, запущено ли приложение.");
  }

  if (response.status === 204) return null;

  if (!response.ok) {
    let message = `Сервер вернул ошибку ${response.status}.`;
    try {
      const problem = (await response.json()) as {
        errors?: Record<string, string[]>;
        title?: string;
      };
      const details = Object.values(problem.errors ?? {}).flat();
      message = details.join(" ") || problem.title || message;
    } catch {
      // Use the generic HTTP error when the response has no problem details.
    }
    throw new Error(message);
  }

  return (await response.json()) as T;
}

export const loadEnergyEvents = () =>
  send<EnergyEvent[]>(API_ENERGY_EVENTS).then((data) => data ?? []);

export const createEnergyEvent = (event: CreateEnergyEventPayload) =>
  send<EnergyEvent>(API_ENERGY_EVENTS, {
    method: "POST",
    body: JSON.stringify({
      timeZoneId: deviceZone(),
      kind: event.kind,
      type: event.type,
      context: event.context,
      impact: event.impact,
      moodImpact: event.moodImpact,
      effort: event.effort,
    }),
  });

export const deleteEnergyEvent = (id: string) =>
  send<null>(`${API_ENERGY_EVENTS}/${encodeURIComponent(id)}`, { method: "DELETE" });

export const loadInsights = () => send<EnergyInsights>(API_ENERGY_INSIGHTS + "?zone=" + encodeURIComponent(deviceZone()));

export const loadRecoveryPlan = () => send<RecoveryPlan>(API_RECOVERY_PLAN);

export const setPlanDay = (id: string, date: string, done: string[], hidden: string[]) =>
  send<RecoveryPlan>(API_RECOVERY_PLAN + "/" + id + "/day", {
    method: "POST", body: JSON.stringify({ date, done, hidden }),
  });
export const editPlan = (id: string, payload: SaveRecoveryPlanPayload) =>
  send<RecoveryPlan>(API_RECOVERY_PLAN + "/" + id + "/edit", { method: "POST", body: JSON.stringify(payload) });
export const finishPlan = (id: string) => send(API_RECOVERY_PLAN + "/" + id + "/finish", { method: "POST" });
export const planHistory = () => send<ArchivedPlan[]>(API_RECOVERY_PLAN + "/history");

export const createRecoveryPlan = (payload: SaveRecoveryPlanPayload) =>
  send<RecoveryPlan>(API_RECOVERY_PLAN, {
    method: "POST", body: JSON.stringify({ ...payload, timeZoneId: deviceZone() }),
  });

export const loadCheckIns = () =>
  send<RecoveryCheckIn[]>(API_RECOVERY_CHECKINS).then((data) => data ?? []);

export const createCheckIn = (payload: CreateCheckInPayload) =>
  send<CreateCheckInResponse>(API_RECOVERY_CHECKINS, {
    method: "POST",
    body: JSON.stringify({ ...payload, timeZoneId: deviceZone() }),
  });

const assessments = "/api/assessments";
export const loadAssessments = () => send<AssessmentData>(assessments);
export const previewFactors = (values: number[]) =>
  send<number[]>(assessments + "/preview", { method: "POST", body: JSON.stringify(values) });
export const saveAssessment = (factors: number[], zones: number[]) =>
  send<AssessmentData>(assessments, { method: "POST", body: JSON.stringify({ factors, zones }) });

export interface BatResult {
  change: { previousAt: string; total: number; scales: number[] } | null;
  id: string;
  createdAt: string;
  total: number;
  scales: number[];
}

export const loadBat = () => send<BatResult[]>(assessments + "/bat12");
export const saveBat = (answers: number[]) =>
  send<BatResult>(assessments + "/bat12", { method: "POST", body: JSON.stringify(answers) });

export function rateAction(actionKey: string, rating: ActionRating | null) {
  const url = API_ENERGY_INSIGHTS + "/feedback";
  return rating === null
    ? send<void>(url + "/" + encodeURIComponent(actionKey), { method: "DELETE" })
    : send<void>(url, { method: "POST", body: JSON.stringify({ actionKey, rating }) });
}

export const updateEnergyEvent = (id: string, payload: CreateEnergyEventPayload) =>
  send<EnergyEvent>(API_ENERGY_EVENTS + "/" + encodeURIComponent(id), {
    method: "POST", body: JSON.stringify(payload),
  });
