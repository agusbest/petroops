import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import api, { errorMessage } from "../api/client";
import TrendChart from "../components/TrendChart";
import { fmt, fmt0, label, shortDate, siteDate } from "../format";
import type { DashboardData, Field, RateDrop } from "../types";

export default function Dashboard() {
  const [fields, setFields] = useState<Field[]>([]);
  const [fieldId, setFieldId] = useState("");
  const [days, setDays] = useState(30);
  const [data, setData] = useState<DashboardData | null>(null);
  const [drops, setDrops] = useState<RateDrop[]>([]);
  const [error, setError] = useState("");

  useEffect(() => {
    api.get<Field[]>("/fields").then((r) => setFields(r.data), () => {});
  }, []);

  useEffect(() => {
    let current = true;
    const params = { fieldId: fieldId || undefined };
    Promise.all([
      api.get<DashboardData>("/dashboard", {
        params: { ...params, from: siteDate(-days), to: siteDate(-1) },
      }),
      api.get<RateDrop[]>("/dashboard/rate-drops", { params }),
    ]).then(
      ([summary, rateDrops]) => {
        if (!current) return;
        setData(summary.data);
        setDrops(rateDrops.data);
        setError("");
      },
      (err) => current && setError(errorMessage(err)),
    );
    return () => {
      current = false;
    };
  }, [fieldId, days]);

  const maxDeferred = Math.max(1, ...(data?.downtime.map((d) => d.deferredOilBbl) ?? []));

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="h3 mb-1">Production dashboard</h1>
          <p className="text-secondary m-0">Fully approved days only</p>
        </div>
        <div className="d-flex gap-2">
          <select
            className="form-select"
            aria-label="Field"
            value={fieldId}
            onChange={(e) => setFieldId(e.target.value)}
          >
            <option value="">All fields</option>
            {fields.map((f) => (
              <option key={f.id} value={f.id}>{f.name}</option>
            ))}
          </select>
          <select
            className="form-select"
            aria-label="Period"
            value={days}
            onChange={(e) => setDays(Number(e.target.value))}
          >
            <option value={7}>Last 7 days</option>
            <option value={30}>Last 30 days</option>
            <option value={90}>Last 90 days</option>
          </select>
        </div>
      </div>

      {error && <div className="alert alert-danger">{error}</div>}
      {!data && !error && <p>Loading…</p>}

      {data && (
        <>
          {data.pendingReview > 0 && (
            <div className="alert alert-warning py-2">
              <Link to="/reports?status=Submitted" className="alert-link">
                {data.pendingReview} reports
              </Link>{" "}
              are waiting for review. Days with open reports are not in these figures yet.
            </div>
          )}

          <div className="stats">
            <Stat name="Average oil" value={fmt0(data.averageOilBopd)} unit="BOPD" />
            <Stat name="Total oil" value={fmt0(data.totalOilBbl)} unit="bbl" />
            <Stat name="Deferred oil" value={fmt0(data.deferredOilBbl)} unit="bbl" />
            <Stat name="Uptime" value={fmt(data.uptimePercent)} unit="%" />
            <Stat name="Water cut" value={fmt(data.waterCutPercent)} unit="%" />
          </div>

          <section className="panel mb-3">
            <h2 className="h6">Daily oil production (bbl)</h2>
            <TrendChart points={data.trend} />
          </section>

          <div className="row g-3">
            <div className="col-lg-6">
              <section className="panel h-100">
                <h2 className="h6">Deferred oil by downtime cause (bbl)</h2>
                {data.downtime.length === 0 && (
                  <p className="text-secondary m-0">No downtime in this period.</p>
                )}
                {data.downtime.map((d) => (
                  <div
                    key={d.category}
                    className="bar-row"
                    title={`${label(d.category)}: ${fmt(d.deferredOilBbl)} bbl in ${fmt(d.hours)} hours`}
                  >
                    <span>{label(d.category)}</span>
                    <div>
                      <div
                        className="bar"
                        style={{ width: `${(d.deferredOilBbl / maxDeferred) * 100}%` }}
                      />
                    </div>
                    <span className="num">{fmt0(d.deferredOilBbl)}</span>
                  </div>
                ))}
              </section>
            </div>
            <div className="col-lg-6">
              <section className="panel h-100">
                <h2 className="h6">Wells with a rate drop</h2>
                <p className="text-secondary small">
                  Latest 24-hour rate at least 15% below the previous 7 reports. Downtime is
                  already excluded.
                </p>
                {drops.length === 0 && <p className="m-0">No wells flagged.</p>}
                {drops.length > 0 && (
                  <div className="table-responsive">
                    <table className="table table-sm m-0">
                      <thead>
                        <tr>
                          <th>Well</th>
                          <th>Date</th>
                          <th className="num">Rate (BOPD)</th>
                          <th className="num">Average</th>
                          <th className="num">Drop</th>
                        </tr>
                      </thead>
                      <tbody>
                        {drops.map((d) => (
                          <tr key={d.wellId}>
                            <td>{d.wellCode}</td>
                            <td>{shortDate(d.reportDate)}</td>
                            <td className="num">{fmt0(d.oilRateBopd)}</td>
                            <td className="num">{fmt0(d.previousAverageBopd)}</td>
                            <td className="num fw-semibold">{fmt(d.dropPercent)}%</td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>
            </div>
          </div>
        </>
      )}
    </>
  );
}

function Stat({ name, value, unit }: { name: string; value: string; unit: string }) {
  return (
    <div className="panel">
      <div className="text-secondary small">{name}</div>
      <div className="stat-value">
        {value} <small>{unit}</small>
      </div>
    </div>
  );
}
