import { useCallback, useEffect, useState } from "react";
import type { FormEvent } from "react";
import api, { errorMessage } from "../api/client";
import { getSession } from "../api/session";
import { fmt, siteDate } from "../format";
import type { Allocation as AllocationItem, Field } from "../types";

export default function Allocation() {
  const session = getSession();
  const [fields, setFields] = useState<Field[]>([]);
  const [items, setItems] = useState<AllocationItem[]>([]);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [form, setForm] = useState({
    fieldId: "",
    productionDate: siteDate(-2),
    meteredOilBbl: "",
  });
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    try {
      const { data } = await api.get<AllocationItem[]>("/allocations", {
        params: { from: siteDate(-14) },
      });
      setItems(data);
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => {
    void load();
    api.get<Field[]>("/fields").then((r) => setFields(r.data), () => {});
  }, [load]);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError("");
    try {
      const { data } = await api.post<AllocationItem>("/allocations", {
        fieldId: Number(form.fieldId),
        productionDate: form.productionDate,
        meteredOilBbl: Number(form.meteredOilBbl),
      });
      setSelectedId(data.id);
      await load();
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setSaving(false);
    }
  }

  const selected = items.find((i) => i.id === selectedId) ?? items[0];

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="h3 mb-1">Production allocation</h1>
          <p className="text-secondary m-0">
            Shares the field's metered oil over its wells, in proportion to approved reports.
          </p>
        </div>
      </div>

      {error && <div className="alert alert-danger" role="alert">{error}</div>}

      {session?.role === "Supervisor" && (
        <form className="panel filters" onSubmit={submit}>
          <div>
            <label className="form-label" htmlFor="field">Field</label>
            <select
              id="field"
              className="form-select"
              required
              value={form.fieldId}
              onChange={(e) => setForm({ ...form, fieldId: e.target.value })}
            >
              <option value="">Choose a field</option>
              {fields.map((f) => (
                <option key={f.id} value={f.id}>{f.name}</option>
              ))}
            </select>
          </div>
          <div>
            <label className="form-label" htmlFor="date">Production date</label>
            <input
              id="date"
              type="date"
              className="form-control"
              required
              max={siteDate()}
              value={form.productionDate}
              onChange={(e) => setForm({ ...form, productionDate: e.target.value })}
            />
          </div>
          <div>
            <label className="form-label" htmlFor="metered">Metered oil (bbl)</label>
            <input
              id="metered"
              type="number"
              min="0"
              step="0.01"
              className="form-control"
              required
              value={form.meteredOilBbl}
              onChange={(e) => setForm({ ...form, meteredOilBbl: e.target.value })}
            />
          </div>
          <button className="btn btn-primary align-self-end" disabled={saving}>
            {saving ? "Calculating…" : "Calculate"}
          </button>
        </form>
      )}

      <div className="row g-3">
        <div className="col-lg-7">
          <section className="panel">
            <h2 className="h6">Last 14 days</h2>
            <div className="table-responsive">
              <table className="table table-sm align-middle m-0">
                <thead>
                  <tr>
                    <th>Date</th>
                    <th>Field</th>
                    <th className="num">Metered</th>
                    <th className="num">Theoretical</th>
                    <th className="num">Factor</th>
                    <th />
                  </tr>
                </thead>
                <tbody>
                  {items.map((i) => (
                    <tr key={i.id} className={i.id === selected?.id ? "table-active" : ""}>
                      <td className="text-nowrap">{i.productionDate}</td>
                      <td className="text-nowrap">{i.fieldName}</td>
                      <td className="num">{fmt(i.meteredOilBbl)}</td>
                      <td className="num">{fmt(i.theoreticalOilBbl)}</td>
                      <td className="num text-nowrap">
                        {i.allocationFactor.toFixed(4)}
                        {!i.withinTolerance && (
                          <span className="badge text-bg-warning ms-1">Check</span>
                        )}
                      </td>
                      <td className="text-end">
                        <button
                          type="button"
                          className="btn btn-sm btn-link"
                          aria-label={`Show wells ${i.fieldName} ${i.productionDate}`}
                          onClick={() => setSelectedId(i.id)}
                        >
                          Wells
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </div>
        {selected && (
          <div className="col-lg-5">
            <section className="panel">
              <h2 className="h6">{selected.fieldName}, {selected.productionDate}</h2>
              <table className="table table-sm m-0">
                <thead>
                  <tr>
                    <th>Well</th>
                    <th className="num">Theoretical (bbl)</th>
                    <th className="num">Allocated (bbl)</th>
                  </tr>
                </thead>
                <tbody>
                  {selected.lines.map((l) => (
                    <tr key={l.wellId}>
                      <td>{l.wellCode}</td>
                      <td className="num">{fmt(l.theoreticalOilBbl)}</td>
                      <td className="num">{fmt(l.allocatedOilBbl)}</td>
                    </tr>
                  ))}
                </tbody>
                <tfoot>
                  <tr className="fw-semibold">
                    <td>Total</td>
                    <td className="num">{fmt(selected.theoreticalOilBbl)}</td>
                    <td className="num">{fmt(selected.meteredOilBbl)}</td>
                  </tr>
                </tfoot>
              </table>
            </section>
          </div>
        )}
      </div>
    </>
  );
}
