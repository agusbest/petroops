export type Role = "Admin" | "Supervisor" | "Operator";
export type ReportStatus = "Draft" | "Submitted" | "Approved" | "Rejected";

export const wellStatuses = ["Active", "ShutIn", "Abandoned"] as const;
export const liftMethods = ["NaturalFlow", "Esp", "GasLift", "SuckerRodPump"] as const;
export const reportStatuses = ["Draft", "Submitted", "Approved", "Rejected"] as const;
export const downtimeCategories = [
  "PlannedMaintenance",
  "EquipmentFailure",
  "PowerFailure",
  "WellIntervention",
  "SurfaceFacility",
  "Other",
] as const;

export interface Session {
  token: string;
  userId: number;
  fullName: string;
  role: Role;
}

export interface Field {
  id: number;
  code: string;
  name: string;
  location: string;
  wellCount: number;
}

export interface Well {
  id: number;
  fieldId: number;
  fieldName: string;
  code: string;
  liftMethod: (typeof liftMethods)[number];
  status: (typeof wellStatuses)[number];
  onStreamDate: string;
  potentialOilBopd: number;
}

export interface ReportListItem {
  id: number;
  reportDate: string;
  wellId: number;
  wellCode: string;
  fieldName: string;
  hoursOnline: number;
  grossLiquidBbl: number;
  waterCutPercent: number;
  oilBbl: number;
  waterBbl: number;
  gasMscf: number;
  deferredOilBbl: number;
  status: ReportStatus;
  createdById: number;
  createdBy: string;
}

export interface Downtime {
  category: (typeof downtimeCategories)[number];
  hours: number;
  deferredOilBbl: number;
  description: string | null;
}

export interface ReportDetail extends ReportListItem {
  tubingPressurePsi: number | null;
  remarks: string | null;
  rejectionReason: string | null;
  version: number;
  downtimeEvents: Downtime[];
}

export interface AuditEntry {
  action: string;
  details: string | null;
  user: string;
  createdAt: string;
}

export interface Paged<T> {
  data: T[];
  page: number;
  totalPages: number;
  total: number;
}

export interface Allocation {
  id: number;
  fieldId: number;
  fieldName: string;
  productionDate: string;
  meteredOilBbl: number;
  theoreticalOilBbl: number;
  allocationFactor: number;
  withinTolerance: boolean;
  calculatedBy: string;
  lines: {
    wellId: number;
    wellCode: string;
    theoreticalOilBbl: number;
    allocatedOilBbl: number;
  }[];
}

export interface DashboardData {
  from: string;
  to: string;
  totalOilBbl: number;
  averageOilBopd: number;
  totalGasMscf: number;
  waterCutPercent: number;
  uptimePercent: number;
  deferredOilBbl: number;
  pendingReview: number;
  trend: { date: string; oilBbl: number }[];
  downtime: { category: string; hours: number; deferredOilBbl: number }[];
}

export interface RateDrop {
  wellId: number;
  wellCode: string;
  fieldName: string;
  reportDate: string;
  oilRateBopd: number;
  previousAverageBopd: number;
  dropPercent: number;
}
