import { useCallback, useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import api, { errorMessage } from "../api/client";
import { getSession } from "../api/session";
import StatusBadge from "../components/StatusBadge";
import { fmt } from "../format";
import { reportStatuses } from "../types";
import type { Field, Paged, ReportListItem, Well } from "../types";
import ReportForm from "./ReportForm";
import ReportView from "./ReportView";

type Open = { mode: "view" | "edit"; id: number } | { mode: "new" } | null;

export default function Reports() {
  const session = getSession();
  const [params, setParams] = useSearchParams();
  const [fields, setFields] = useState<Field[]>([]);
  const [wells, setWells] = useState<Well[]>([]);
  const [result, setResult] = useState<Paged<ReportListItem> | null>(null);
  const [open, setOpen] = useState<Open>(null);
  const [error, setError] = useState("");

  const query = params.toString();

  const load = useCallback(async () => {
    try {
      const { data } = await api.get<Paged<ReportListItem>>(
        `/production-reports?pageSize=15&${query}`,
      );
      setResult(data);
      setError("");
    } catch (err) {
      setError(errorMessage(err));
    }
  }, [query]);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    Promise.all([api.get<Field[]>("/fields"), api.get<Well[]>("/wells")]).then(
      ([f, w]) => {
        setFields(f.data);
        setWells(w.data);
      },
      () => {},
    );
  }, []);

  function setFilter(name: string, value: string) {
    const next = new URLSearchParams(params);
    if (value) next.set(name, value);
    else next.delete(name);
    if (name !== "page") next.delete("page");
    setParams(next);
  }

  async function exportCsv() {
    try {
      const { data } = await api.get(`/production-reports/export?${query}`, {
        responseType: "blob",
      });
      const url = URL.createObjectURL(data);
      const link = document.createElement("a");
      link.href = url;
      link.download = "production-reports.csv";
      link.click();
      URL.revokeObjectURL(url);
    } catch {
      setError("The export failed. Try a shorter period.");
    }
  }

  function finish() {
    setOpen(null);
    void load();
  }

  return (
    <>
      <div className="page-head">
        <h1 className="h3 m-0">Daily production reports</h1>
        <div className="d-flex gap-2">
          <button type="button" className="btn btn-outline-secondary" onClick={exportCsv}>
            Export CSV
          </button>
          {session?.role === "Operator" && (
            <button
              type="button"
              className="btn btn-primary"
              onClick={() => setOpen({ mode: "new" })}
            >
              New report
            </button>
          )}
        </div>
      </div>

      <div className="filters">
        <select
          className="form-select"
          aria-label="Field"
          value={params.get("fieldId") ?? ""}
          onChange={(e) => setFilter("fieldId", e.target.value)}
        >
          <option value="">All fields</option>
          {fields.map((f) => (
            <option key={f.id} value={f.id}>{f.name}</option>
          ))}
        </select>
        <select
          className="form-select"
          aria-label="Status"
          value={params.get("status") ?? ""}
          onChange={(e) => setFilter("status", e.target.value)}
        >
          <option value="">All statuses</option>
          {reportStatuses.map((s) => <option key={s}>{s}</option>)}
        </select>
        <input
          type="date"
          className="form-control"
          aria-label="From date"
          value={params.get("from") ?? ""}
          onChange={(e) => setFilter("from", e.target.value)}
        />
        <input
          type="date"
          className="form-control"
          aria-label="To date"
          value={params.get("to") ?? ""}
          onChange={(e) => setFilter("to", e.target.value)}
        />
      </div>

      {error && <div className="alert alert-danger">{error}</div>}

      <section className="panel p-0">
        <div className="table-responsive">
          <table className="table table-hover align-middle m-0">
            <thead>
              <tr>
                <th>Date</th>
                <th>Well</th>
                <th>Field</th>
                <th className="num">Hours</th>
                <th className="num">Oil (bbl)</th>
                <th className="num">Water cut</th>
                <th className="num">Gas (Mscf)</th>
                <th className="num">Deferred (bbl)</th>
                <th>Status</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {result?.data.map((r) => (
                <tr key={r.id}>
                  <td className="text-nowrap">{r.reportDate}</td>
                  <td className="text-nowrap fw-medium">{r.wellCode}</td>
                  <td className="text-nowrap">{r.fieldName}</td>
                  <td className="num">{fmt(r.hoursOnline)}</td>
                  <td className="num">{fmt(r.oilBbl)}</td>
                  <td className="num">{fmt(r.waterCutPercent)}%</td>
                  <td className="num">{fmt(r.gasMscf)}</td>
                  <td className="num">{fmt(r.deferredOilBbl)}</td>
                  <td><StatusBadge status={r.status} /></td>
                  <td className="text-end">
                    <button
                      type="button"
                      className="btn btn-sm btn-outline-primary"
                      aria-label={`Open report ${r.wellCode} ${r.reportDate}`}
                      onClick={() => setOpen({ mode: "view", id: r.id })}
                    >
                      Open
                    </button>
                  </td>
                </tr>
              ))}
              {result?.data.length === 0 && (
                <tr>
                  <td colSpan={10} className="text-center text-secondary py-4">
                    No reports match these filters.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </section>

      {result && result.totalPages > 1 && (
        <div className="d-flex justify-content-between align-items-center mt-3">
          <span className="text-secondary">
            Page {result.page} of {result.totalPages} ({result.total} reports)
          </span>
          <div className="btn-group">
            <button
              type="button"
              className="btn btn-outline-secondary"
              disabled={result.page <= 1}
              onClick={() => setFilter("page", String(result.page - 1))}
            >
              Previous
            </button>
            <button
              type="button"
              className="btn btn-outline-secondary"
              disabled={result.page >= result.totalPages}
              onClick={() => setFilter("page", String(result.page + 1))}
            >
              Next
            </button>
          </div>
        </div>
      )}

      {open?.mode === "view" && (
        <ReportView
          id={open.id}
          onClose={() => setOpen(null)}
          onEdit={() => setOpen({ mode: "edit", id: open.id })}
          onChanged={finish}
        />
      )}
      {(open?.mode === "new" || open?.mode === "edit") && (
        <ReportForm
          id={open.mode === "edit" ? open.id : undefined}
          wells={wells.filter((w) => w.status !== "Abandoned")}
          onClose={() => setOpen(null)}
          onSaved={finish}
        />
      )}
    </>
  );
}
