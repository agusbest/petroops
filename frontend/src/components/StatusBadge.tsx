import type { ReportStatus } from "../types";

const colors: Record<ReportStatus, string> = {
  Draft: "text-bg-light border",
  Submitted: "text-bg-warning",
  Approved: "text-bg-success",
  Rejected: "text-bg-danger",
};

export default function StatusBadge({ status }: { status: ReportStatus }) {
  return <span className={`badge ${colors[status]}`}>{status}</span>;
}
