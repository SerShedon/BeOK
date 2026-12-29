import type { DailyAdjustment, EnergyEvent } from "../api/types";

// Local calendar dates are for display only. The API owns plan adaptation and weekly periods.
function isSameDay(timestamp: string, date: Date): boolean {
  return new Date(timestamp).toDateString() === date.toDateString();
}

export function todayAdjustment(adjustment: DailyAdjustment | null | undefined, date: Date) {
  return adjustment && isSameDay(adjustment.checkInAt, date) ? adjustment : null;
}

export function journalEntries(events: EnergyEvent[], today?: Date) {
  return events
    .filter(event => !today || isSameDay(event.createdAt, today))
    .sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt));
}

export function localDateKey(date: Date): string {
  const pad = (n: number) => String(n).padStart(2, "0");
  return [date.getFullYear(), pad(date.getMonth() + 1), pad(date.getDate())].join("-");
}
