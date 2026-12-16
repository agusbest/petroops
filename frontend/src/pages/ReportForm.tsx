import { useEffect, useState } from "react";
import type { FormEvent } from "react";
import api, { errorMessage } from "../api/client";
import Modal from "../components/Modal";
import { fmt, label, siteDate } from "../format";
import { downtimeCategories } from "../types";
import type { ReportDetail, Well } from "../types";

interface Props {
  id?: number;
  wells: Well[];
  onClose: () => void;
  onSaved: () => void;
}

interface DowntimeRow {
  category: string;
  hours: string;
  description: string;
}

const emptyForm = {
  wellId: "",
  reportDate: siteDate(-1),
  hoursOnline: "24",
  grossLiquidBbl: "",
  waterCutPercent: "",
  gasMscf: "",
  tubingPressurePsi: "",
  remarks: "",
};

export default function ReportForm({ id, wells, onClose, onSaved }: Props) {
  const [form, setForm] = useState(emptyForm);
  const [downtime, setDowntime] = useState<DowntimeRow[]>([]);
  const [version, setVersion] = useState<number | null>(null);
  const [ready, setReady] = useState(id === undefined);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  useEffect(() => {
    if (id === undefined) return;
    api.get<ReportDetail>(`/production-reports/${id}`).then(
      ({ data }) => {
        setForm({
          wellId: String(data.wellId),
          reportDate: data.reportDate,
          hoursOnline: String(data.hoursOnline),
          grossLiquidBbl: String(data.grossLiquidBbl),
          waterCutPercent: String(data.waterCutPercent),
          gasMscf: String(data.gasMscf),
          tubingPressurePsi: data.tubingPressurePsi === null ? "" : String(data.tubingPressurePsi),
          remarks: data.remarks ?? "",
        });
        setDowntime(
          data.downtimeEvents.map((d) => ({
            category: d.category,
            hours: String(d.hours),
            description: d.description ?? "",
          })),
        );
        setVersion(data.version);
        setReady(true);
      },
      (err) => setError(errorMessage(err)),
    );
  }, [id]);

  const set = (name: keyof typeof emptyForm, value: string) =>
    setForm((f) => ({ ...f, [name]: value }));

  const setRow = (index: number, change: Partial<DowntimeRow>) =>
    setDowntime((rows) => rows.map((r, i) => (i === index ? { ...r, ...change } : r)));

  const totalHours =
    Number(form.hoursOnline) + downtime.reduce((sum, d) => sum + Number(d.hours), 0);
  const balanced = Math.abs(totalHours - 24) < 0.001;

  async function submit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError("");

    const body = {
      wellId: Number(form.wellId),
      reportDate: form.reportDate,
      hoursOnline: Number(form.hoursOnline),
      grossLiquidBbl: Number(form.grossLiquidBbl),
      waterCutPercent: Number(form.waterCutPercent),
      gasMscf: Number(form.gasMscf),
      tubingPressurePsi: form.tubingPressurePsi === "" ? null : Number(form.tubingPressurePsi),
      remarks: form.remarks,
      downtimeEvents: downtime.map((d) => ({ ...d, hours: Number(d.hours) })),
      version,
    };

    try {
      if (id === undefined) await api.post("/production-reports", body);
      else await api.put(`/production-reports/${id}`, body);
      onSaved();
    } catch (err) {
      setError(errorMessage(err));
      setSaving(false);
    }
  }

  const number = (name: keyof typeof emptyForm, text: string, max: number, required = true) => (
    <div className="col-6 col-md-4">
      <label className="form-label" htmlFor={name}>{text}</label>
      <input
        id={name}
        type="number"
        className="form-control"
        min="0"
        max={max}
        step="0.01"
        required={required}
        value={form[name]}
        onChange={(e) => set(name, e.target.value)}
      />
    </div>
  );

  return (
    <Modal title={id === undefined ? "New daily report" : "Edit daily report"} onClose={onClose}>
      {error && <div className="alert alert-danger py-2" role="alert">{error}</div>}
      {!ready && !error && <p>Loading…</p>}
      {ready && (
        <form onSubmit={submit}>
          <div className="row g-3">
            <div className="col-6 col-md-8">
              <label className="form-label" htmlFor="wellId">Well</label>
              <select
                id="wellId"
                className="form-select"
                required
                value={form.wellId}
                onChange={(e) => set("wellId", e.target.value)}
              >
                <option value="">Choose a well</option>
                {wells.map((w) => (
                  <option key={w.id} value={w.id}>{w.code} ({w.fieldName})</option>
                ))}
              </select>
            </div>
            <div className="col-6 col-md-4">
              <label className="form-label" htmlFor="reportDate">Production date</label>
              <input
                id="reportDate"
                type="date"
                className="form-control"
                required
                max={siteDate()}
                value={form.reportDate}
                onChange={(e) => set("reportDate", e.target.value)}
              />
            </div>
            {number("hoursOnline", "Hours online", 24)}
            {number("grossLiquidBbl", "Gross liquid (bbl)", 1000000)}
            {number("waterCutPercent", "Water cut (%)", 100)}
            {number("gasMscf", "Gas (Mscf)", 10000000)}
            {number("tubingPressurePsi", "Tubing pressure (psi)", 20000, false)}
          </div>

          <div className="d-flex justify-content-between align-items-center mt-4 mb-2">
            <h3 className="h6 m-0">Downtime</h3>
            <button
              type="button"
              className="btn btn-sm btn-outline-secondary"
              onClick={() =>
                setDowntime((rows) => [
                  ...rows,
                  {
                    category: "PlannedMaintenance",
                    hours: String(Math.max(0, Math.round((24 - totalHours) * 100) / 100) || ""),
                    description: "",
                  },
                ])
              }
            >
              Add downtime
            </button>
          </div>
          {downtime.map((row, i) => (
            <div key={i} className="downtime-row">
              <select
                className="form-select"
                aria-label="Cause"
                value={row.category}
                onChange={(e) => setRow(i, { category: e.target.value })}
              >
                {downtimeCategories.map((c) => (
                  <option key={c} value={c}>{label(c)}</option>
                ))}
              </select>
              <input
                type="number"
                className="form-control"
                aria-label="Downtime hours"
                placeholder="Hours"
                min="0.01"
                max="24"
                step="0.01"
                required
                value={row.hours}
                onChange={(e) => setRow(i, { hours: e.target.value })}
              />
              <input
                className="form-control"
                aria-label="Downtime description"
                placeholder="Description"
                maxLength={300}
                value={row.description}
                onChange={(e) => setRow(i, { description: e.target.value })}
              />
              <button
                type="button"
                className="btn btn-outline-danger"
                onClick={() => setDowntime((rows) => rows.filter((_, j) => j !== i))}
              >
                Remove
              </button>
            </div>
          ))}
          <p className={balanced ? "text-secondary small" : "text-danger small"}>
            Hours online plus downtime: {fmt(totalHours)} of 24
          </p>

          <label className="form-label" htmlFor="remarks">Remarks</label>
          <textarea
            id="remarks"
            className="form-control mb-3"
            rows={2}
            maxLength={500}
            value={form.remarks}
            onChange={(e) => set("remarks", e.target.value)}
          />
          <div className="text-end">
            <button className="btn btn-primary" disabled={saving || !balanced}>
              {saving ? "Saving…" : "Save draft"}
            </button>
          </div>
        </form>
      )}
    </Modal>
  );
}
