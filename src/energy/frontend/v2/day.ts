import type { ActionRating } from "../api/types";
import { send } from "../api/client";

export type Metric = "sleep" | "steps" | "screen";
export type Quest = "walk" | "stretch" | "workout" | "music" | "talk";
export interface Answers {
  mood: number | null;
  energy: number | null;
  sleep: number | null;
  sleepPlus: boolean;
  screen: number | null;
  screenPlus: boolean;
  steps: number | null;
  stepsPlus: boolean;
  goal: number;
  rest: boolean | null;
  alcohol: boolean | null;
  walk: boolean | null;
  stretch: boolean | null;
  workout: boolean;
  music: boolean;
  talk: boolean;
}
export interface Entry extends Answers {
  day: string;
  updatedAt: string;
  moodAt: string | null;
  energyAt: string | null;
  walkAt: string | null;
  experience: number;
  revision: number;
}
interface QuestLinks {
  planId?:string|null; stepKey?:string|null; previousId?:string|null; rating?:ActionRating|null;
}
export interface PersonalQuest extends QuestLinks {
  sourceId?:string|null; occurrence?:string|null; completedDay?:string|null;
  id:string; title:string; gift:string; period:number; due:string; pinned:boolean; repeatMask:number;
  cancelled:boolean; completedAt:string|null; receivedAt:string|null; reminder:string|null; reward:number;
}
export interface Progress {
  restDays:number;
  level:number; today:number; total:number; week:number; revision:number;
  periodLevels:number[];
  saved:{diary:boolean;plans:boolean;weekly:boolean;bat:boolean;checkIns:boolean};
  rewards:number[]; thresholds:number[]; quests:PersonalQuest[];
}
export interface Command extends QuestLinks {
  action:"rest"|"rate"|"create"|"activity"|"edit"|"complete"|"cancel"|"undo"|"pin"|"repeat"|"receive"|"remind";
  id?:string; title?:string; gift?:string; period?:number; due?:string; reminder?:string|null; repeatMask?:number;
}
export interface Daily {
  progress:Progress;
  day: string;
  current: Entry | null;
  recentWalk: boolean | null;
  yesterday: boolean;
  effects: string[];
  effectWeek: { day: string; effects: string[] | null }[];
  history: Pick<Entry, "day" | "mood" | "energy" | "experience" | Metric | `${Metric}Plus`>[];
}

export const empty = (): Answers => ({
  mood: null, energy: null, sleep: null, sleepPlus: false, screen: null, screenPlus: false,
  steps: null, stepsPlus: false, goal: 7000, rest: null, alcohol: null, walk: null,
  stretch: null, workout: false, music: false, talk: false,
});

export function measurement(key: Metric, n: number | null, plus: boolean) {
  if (n === null) return "—";
  if (key === "steps") return n.toLocaleString("ru-RU") + (plus ? "+" : "") + " шагов";
  if (plus) return n / 60 + "+ ч";
  return [n >= 60 ? Math.floor(n / 60) + " ч" : "", n % 60 || !n ? n % 60 + " мин" : ""].filter(Boolean).join(" ");
}

export function requestDay(day?: Daily, draft?: Answers, renewWalk = false) {
  const zone = encodeURIComponent(Intl.DateTimeFormat().resolvedOptions().timeZone);
  const body = day && draft ? JSON.stringify({
    ...draft, day: day.day, revision: day.current?.revision ?? 0, renewWalk,
  }, [...Object.keys(empty()), "day", "revision", "renewWalk"]) : undefined;
  return send<Daily>("/api/daily-state?zone=" + zone, { method: body ? "POST" : "GET", body });
}

export function requestQuest(data:Daily, command:Command) {
  const zone=encodeURIComponent(Intl.DateTimeFormat().resolvedOptions().timeZone);
  return send<Daily>("/api/daily-state/quests?zone="+zone, {
    method:"POST", body:JSON.stringify({...command, day:data.day, revision:data.progress.revision}),
  });
}

export const moods = ["Нет оценки","Тяжело","Грустно","Спокойно","Хорошо","Отлично"];
