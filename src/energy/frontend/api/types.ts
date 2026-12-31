export type EnergyEventKind = "drainer" | "restorer";

export interface EnergyEvent {
  moodImpact?: number | null;
  id: string;
  kind: EnergyEventKind;
  type: string;
  context: string;
  impact: number;
  effort: number | null;
  createdAt: string;
}

export interface CreateEnergyEventPayload {
  moodImpact?: number | null;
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
  eventIds?: string[];
  type: string;
  count: number;
  averageImpact: number;
  averageEffort: number;
}

export type ActionRating = "helped" | "neutral" | "worse";

export interface EnergyAction {
  actionKey: string;
  rating: ActionRating | null;
  title: string;
  detail: string;
  effect: string;
  difficulty: string;
}

export interface DayCounts {
  date: string;
  drainerCount: number;
  restorerCount: number;
}

export interface FactorLeader {
  type: string;
  count: number;
  average: number;
  eventIds: string[];
}
export type WeeklyLeaders = Record<"strongestLoss" | "mostFrequentLoss" | "strongestGain" | "moodLoss" | "moodGain", FactorLeader[]>;
export interface EnergyInsights {
  leaders?: WeeklyLeaders;
  comparison: {
    previousPeriod: EnergyPeriod;
    previousDrainerCount: number;
    previousRestorerCount: number;
    drainerChange: number | null;
    restorerChange: number | null;
  };
  days: DayCounts[];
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
  createdAt: string;
}

export interface DailyAdjustment {
  note: string;
  checkInAt: string;
  energy: number;
  stress: number;
  progress: CheckInProgress;
  overload: boolean;
  baselineLoad: number;
  suggestSimplification: boolean;
}

export interface ArchivedPlan {
  plan: RecoveryPlan;
  endedOn: string;
  reason: "finished" | "expired" | "replaced";
  checkIns: RecoveryCheckIn[];
}

export interface RecoveryPlan {
  id: string;
  today: string;
  endDate: string;
  log: {
    days: { date: string; done: string[]; hidden: string[] }[];
    versions: { changedAt: string; goal: string; criteria: string; priorities: string[]; practices: string[] }[];
  };
  goal: RecoveryGoal;
  priorities: string[];
  practices: string[];
  loadScore: number;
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
  loadScore: number;
  id: string;
  energy: number;
  stress: number;
  progress: CheckInProgress;
  overload: boolean;
  createdAt: string;
}

export interface CreateCheckInPayload {
  planId: string;
  energy: number;
  stress: number;
  progress: CheckInProgress;
  overload: boolean;
}

export interface CreateCheckInResponse {
  checkIn: RecoveryCheckIn;
  plan: RecoveryPlan;
}

export interface AssessmentData {
  factors: { title: string; question: string; explanation: string; action: string }[];
  zones: { title: string; question: string }[];
  history: {
    id: string;
    createdAt: string;
    factors: number[];
    ranking: number[];
    zones: number[];
    changes: string[] | null;
  }[];
}
