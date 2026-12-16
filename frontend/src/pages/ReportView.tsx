import { useEffect, useState } from "react";
import api, { errorMessage } from "../api/client";
import { getSession } from "../api/session";
import Modal from "../components/Modal";
import StatusBadge from "../components/StatusBadge";
import { fmt, label } from "../format";
import type { AuditEntry, ReportDetail } from "../types";

interface Props {
  id: number;
  onClose: () => void;
  onEdit: () => void;
  onChanged: () => void;
}

export default function ReportView({ id, onClose, onEdit, onChanged }: Props) {
  const session = getSession();
  const [report, setReport] = useState<ReportDetail | null>(null);
  const [history, setHistory] = useState<AuditEntry[]>([]);
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    Promise.all([
      api.get<ReportDetail>(`/production-reports/${id}`),
      api.get<AuditEntry[]>(`/production-reports/${id}/history`),
    ]).then(
      ([r, h]) => {
        setReport(r.data);
        setHistory(h.data);
      },
      (err) => setError(errorMessage(err)),
    );
  }, [id]);

  async function act(action: "submit" | "approve" | "reject") {
    setBusy(true);
    setError("");
    try {
      await api.post(
        `/production-reports/${id}/${action}`,
        action === "reject" ? { reason } : undefined,
      );
      onChanged();
    } catch (err) {
      setError(errorMessage(err));
      setBusy(false);
    }
  }

  const canEdit =
    report !== null &&
    session?.role === "Operator" &&
    session.userId === report.createdById &&
    (report.status === "Draft" || report.status === "Rejected");
  const canReview = session?.role === "Supervisor" && report?.status === "Submitted";

  return (
    <Modal title={report ? `${report.wellCode}, ${report.reportDate}` : "Report"} onClose={onClose}>
      {error && <div className="alert alert-danger py-2" role="alert">{error}</div>}
      {!report && !error && <p>Loading…</p>}
      {report && (
        <>
          <p>
            <StatusBadge status={report.status} /> {report.fieldName}, reported by {report.createdBy}
          </p>
          {report.rejectionReason && (
            <div className="alert alert-danger py-2">Rejected: {report.rejectionReason}</div>
          )}
          <dl className="facts">
            <Fact name="Hours online" value={fmt(report.hoursOnline)} />
            <Fact name="Gross liquid" value={`${fmt(report.grossLiquidBbl)} bbl`} />
            <Fact name="Water cut" value={`${fmt(report.waterCutPercent)}%`} />
            <Fact name="Oil" value={`${fmt(report.oilBbl)} bbl`} />
            <Fact name="Water" value={`${fmt(report.waterBbl)} bbl`} />
            <Fact name="Gas" value={`${fmt(report.gasMscf)} Mscf`} />
            <Fact name="Deferred oil" value={`${fmt(report.deferredOilBbl)} bbl`} />
            <Fact
              name="Tubing pressure"
              value={report.tubingPressurePsi === null ? "–" : `${fmt(report.tubingPressurePsi)} psi`}
            />
          </dl>
          {report.downtimeEvents.length > 0 && (
            <>
              <h3 className="h6">Downtime</h3>
              <ul>
                {report.downtimeEvents.map((d, i) => (
                  <li key={i}>
                    {label(d.category)}, {fmt(d.hours)} h, {fmt(d.deferredOilBbl)} bbl deferred
                    {d.description && ` (${d.description})`}
                  </li>
                ))}
              </ul>
            </>
          )}
          {report.remarks && <p>Remarks: {report.remarks}</p>}
          {history.length > 0 && (
            <details className="mb-3">
              <summary>Change history ({history.length})</summary>
              <ul className="small mt-2">
                {history.map((h, i) => (
                  <li key={i}>
                    {new Date(h.createdAt).toLocaleString("en-GB")}: {h.action} by {h.user}
                    {h.details && <div className="text-secondary">{h.details}</div>}
                  </li>
                ))}
              </ul>
            </details>
          )}
          {canReview && (
            <>
              <label className="form-label" htmlFor="reason">Reason (required to reject)</label>
              <input
                id="reason"
                className="form-control mb-3"
                value={reason}
                maxLength={500}
                onChange={(e) => setReason(e.target.value)}
              />
            </>
          )}
          <div className="d-flex justify-content-end gap-2">
            {canEdit && (
              <>
                <button type="button" className="btn btn-outline-primary" onClick={onEdit}>
                  Edit
                </button>
                <button
                  type="button"
                  className="btn btn-primary"
                  disabled={busy}
                  onClick={() => act("submit")}
                >
                  Submit for review
                </button>
              </>
            )}
            {canReview && (
              <>
                <button
                  type="button"
                  className="btn btn-outline-danger"
                  disabled={busy || reason.trim().length < 5}
                  onClick={() => act("reject")}
                >
                  Reject
                </button>
                <button
                  type="button"
                  className="btn btn-success"
                  disabled={busy}
                  onClick={() => act("approve")}
                >
                  Approve
                </button>
              </>
            )}
          </div>
        </>
      )}
    </Modal>
  );
}

function Fact({ name, value }: { name: string; value: string }) {
  return (
    <div>
      <dt>{name}</dt>
      <dd>{value}</dd>
    </div>
  );
}
