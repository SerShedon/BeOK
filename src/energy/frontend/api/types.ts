export type EnergyEventKind = "drainer" | "restorer";

export interface EnergyEvent {
  id: string;
  kind: EnergyEventKind;
  type: string;
  context: string;
  impact: number;
  effort: number | null;
  createdAt: string;
}

export interface CreateEnergyEventPayload {
  kind: EnergyEventKind;
  type: string;
  context: string;
  impact: number;
  effort: number | null;
}

export interface EnergyPeriod {
  startAt: string;
  endAt: string;
}

export interface EnergySummary {
  drainerCount: number;
  restorerCount: number;
  averageImpact: number | null;
}

export interface EnergyPattern {
  type: string;
  count: number;
  averageImpact: number;
  averageEffort: number;
}

export interface EnergyAction {
  title: string;
  detail: string;
  effect: string;
  difficulty: string;
}

export interface EnergyInsights {
  period: EnergyPeriod;
  summary: EnergySummary;
  drainers: EnergyPattern[];
  restorers: EnergyPattern[];
  quickWins: EnergyPattern[];
  actions: EnergyAction[];
}

export interface RecoveryGoal {
  text: string;
  horizonDays: number;
  criteria: string;
}

export interface DailyAdjustment {
  note: string;
  [key: string]: unknown;
}

export interface RecoveryPlan {
  id: string;
  goal: RecoveryGoal;
  priorities: string[];
  practices: string[];
  loadScore: number;
  createdAt: string;
  dailyAdjustment: DailyAdjustment | null;
}

export interface SaveRecoveryPlanPayload {
  goalText: string;
  horizonDays: number;
  criteriaText: string;
  priorities: string[];
  practices: string[];
}

export type CheckInProgress = "on-track" | "partial" | "off-track";

export interface RecoveryCheckIn {
  id: string;
  planId: string;
  energy: number;
  stress: number;
  progress: CheckInProgress;
  overload: boolean;
  createdAt: string;
}

export interface CreateCheckInPayload {
  energy: number;
  stress: number;
  progress: CheckInProgress;
  overload: boolean;
}

export interface CreateCheckInResponse {
  checkIn: RecoveryCheckIn;
  plan: RecoveryPlan;
}
