import { useCallback, useEffect, useState } from "react";
import type { FormEvent } from "react";
import api, { errorMessage } from "../api/client";
import { getSession } from "../api/session";
import Modal from "../components/Modal";
import { fmt, label, siteDate } from "../format";
import { liftMethods, wellStatuses } from "../types";
import type { Field, Well } from "../types";

export default function Wells() {
  const isAdmin = getSession()?.role === "Admin";
  const [fields, setFields] = useState<Field[]>([]);
  const [wells, setWells] = useState<Well[]>([]);
  const [editing, setEditing] = useState<Well | "new" | null>(null);
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    try {
      const [f, w] = await Promise.all([api.get<Field[]>("/fields"), api.get<Well[]>("/wells")]);
      setFields(f.data);
      setWells(w.data);
    } catch (err) {
      setError(errorMessage(err));
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <>
      <div className="page-head">
        <h1 className="h3 m-0">Wells</h1>
        {isAdmin && (
          <button type="button" className="btn btn-primary" onClick={() => setEditing("new")}>
            Add well
          </button>
        )}
      </div>
      {error && <div className="alert alert-danger">{error}</div>}
      <section className="panel p-0">
        <div className="table-responsive">
          <table className="table align-middle m-0">
            <thead>
              <tr>
                <th>Well</th>
                <th>Field</th>
                <th>Lift method</th>
                <th>On stream</th>
                <th className="num">Potential (BOPD)</th>
                <th>Status</th>
                {isAdmin && <th />}
              </tr>
            </thead>
            <tbody>
              {wells.map((w) => (
                <tr key={w.id}>
                  <td className="fw-medium">{w.code}</td>
                  <td>{w.fieldName}</td>
                  <td>{label(w.liftMethod)}</td>
                  <td>{w.onStreamDate}</td>
                  <td className="num">{fmt(w.potentialOilBopd)}</td>
                  <td>{label(w.status)}</td>
                  {isAdmin && (
                    <td className="text-end">
                      <button
                        type="button"
                        className="btn btn-sm btn-outline-primary"
                        aria-label={`Edit ${w.code}`}
                        onClick={() => setEditing(w)}
                      >
                        Edit
                      </button>
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </section>
      {editing && (
        <WellForm
          well={editing === "new" ? null : editing}
          fields={fields}
          onClose={() => setEditing(null)}
          onSaved={() => {
            setEditing(null);
            void load();
          }}
        />
      )}
    </>
  );
}

interface FormProps {
  well: Well | null;
  fields: Field[];
  onClose: () => void;
  onSaved: () => void;
}

function WellForm({ well, fields, onClose, onSaved }: FormProps) {
  const [form, setForm] = useState({
    fieldId: String(well?.fieldId ?? ""),
    code: well?.code ?? "",
    liftMethod: well?.liftMethod ?? "NaturalFlow",
    status: well?.status ?? "Active",
    onStreamDate: well?.onStreamDate ?? siteDate(),
    potentialOilBopd: String(well?.potentialOilBopd ?? ""),
  });
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState("");

  const set = (name: keyof typeof form, value: string) =>
    setForm((f) => ({ ...f, [name]: value }));

  async function submit(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    setError("");
    const body = {
      ...form,
      fieldId: Number(form.fieldId),
      potentialOilBopd: Number(form.potentialOilBopd),
    };
    try {
      if (well) await api.put(`/wells/${well.id}`, body);
      else await api.post("/wells", body);
      onSaved();
    } catch (err) {
      setError(errorMessage(err));
      setSaving(false);
    }
  }

  return (
    <Modal title={well ? `Edit ${well.code}` : "Add well"} onClose={onClose}>
      {error && <div className="alert alert-danger py-2" role="alert">{error}</div>}
      <form className="row g-3" onSubmit={submit}>
        <div className="col-6">
          <label className="form-label" htmlFor="code">Well code</label>
          <input
            id="code"
            className="form-control"
            required
            maxLength={30}
            value={form.code}
            onChange={(e) => set("code", e.target.value)}
          />
        </div>
        <div className="col-6">
          <label className="form-label" htmlFor="well-field">Field</label>
          <select
            id="well-field"
            className="form-select"
            required
            value={form.fieldId}
            onChange={(e) => set("fieldId", e.target.value)}
          >
            <option value="">Choose a field</option>
            {fields.map((f) => (
              <option key={f.id} value={f.id}>{f.name}</option>
            ))}
          </select>
        </div>
        <div className="col-6">
          <label className="form-label" htmlFor="lift">Lift method</label>
          <select
            id="lift"
            className="form-select"
            value={form.liftMethod}
            onChange={(e) => set("liftMethod", e.target.value)}
          >
            {liftMethods.map((m) => <option key={m} value={m}>{label(m)}</option>)}
          </select>
        </div>
        <div className="col-6">
          <label className="form-label" htmlFor="well-status">Status</label>
          <select
            id="well-status"
            className="form-select"
            value={form.status}
            onChange={(e) => set("status", e.target.value)}
          >
            {wellStatuses.map((s) => <option key={s} value={s}>{label(s)}</option>)}
          </select>
        </div>
        <div className="col-6">
          <label className="form-label" htmlFor="onstream">On-stream date</label>
          <input
            id="onstream"
            type="date"
            className="form-control"
            required
            value={form.onStreamDate}
            onChange={(e) => set("onStreamDate", e.target.value)}
          />
        </div>
        <div className="col-6">
          <label className="form-label" htmlFor="potential">Potential (BOPD)</label>
          <input
            id="potential"
            type="number"
            min="0"
            max="100000"
            step="0.01"
            className="form-control"
            required
            value={form.potentialOilBopd}
            onChange={(e) => set("potentialOilBopd", e.target.value)}
          />
        </div>
        <div className="col-12 text-end">
          <button className="btn btn-primary" disabled={saving}>
            {saving ? "Saving…" : "Save well"}
          </button>
        </div>
      </form>
    </Modal>
  );
}
