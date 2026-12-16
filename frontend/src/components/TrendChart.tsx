import { useState } from "react";
import { fmt0, shortDate } from "../format";

interface Props {
  points: { date: string; oilBbl: number }[];
}

const W = 760;
const H = 250;
const M = { top: 14, right: 14, bottom: 28, left: 54 };

function niceMax(value: number) {
  const step = 10 ** Math.floor(Math.log10(Math.max(value, 1)));
  return ([1, 1.5, 2, 3, 4, 5, 8, 10].find((m) => m * step >= value) ?? 10) * step;
}

/** One series, so the card title names it and no legend is needed. */
export default function TrendChart({ points }: Props) {
  const [active, setActive] = useState<number | null>(null);

  if (points.length === 0)
    return <p className="text-secondary m-0">No approved reports in this period.</p>;

  const max = niceMax(Math.max(...points.map((p) => p.oilBbl)));
  const innerW = W - M.left - M.right;
  const innerH = H - M.top - M.bottom;
  const x = (i: number) =>
    M.left + (points.length === 1 ? innerW / 2 : (i / (points.length - 1)) * innerW);
  const y = (v: number) => M.top + innerH - (v / max) * innerH;
  const every = Math.max(1, Math.ceil(points.length / 7));
  const hit = active === null ? null : points[active];

  function pick(clientX: number, box: DOMRect) {
    const px = ((clientX - box.left) / box.width) * W;
    const i = Math.round(((px - M.left) / innerW) * (points.length - 1));
    setActive(Math.min(points.length - 1, Math.max(0, i || 0)));
  }

  return (
    <div className="chart">
      <svg
        viewBox={`0 0 ${W} ${H}`}
        role="img"
        aria-label="Daily oil production in barrels"
        onPointerMove={(e) => pick(e.clientX, e.currentTarget.getBoundingClientRect())}
        onPointerLeave={() => setActive(null)}
      >
        {[0, 0.25, 0.5, 0.75, 1].map((t) => (
          <g key={t}>
            <line className="grid" x1={M.left} x2={W - M.right} y1={y(max * t)} y2={y(max * t)} />
            <text x={M.left - 8} y={y(max * t) + 4} textAnchor="end">
              {fmt0(max * t)}
            </text>
          </g>
        ))}
        {points.map((p, i) =>
          i % every === 0 ? (
            <text key={p.date} x={x(i)} y={H - 8} textAnchor="middle">
              {shortDate(p.date)}
            </text>
          ) : null,
        )}
        <polyline
          className="line"
          points={points.map((p, i) => `${x(i)},${y(p.oilBbl)}`).join(" ")}
        />
        {active !== null && hit && (
          <>
            <line className="crosshair" x1={x(active)} x2={x(active)} y1={M.top} y2={H - M.bottom} />
            <circle className="dot" cx={x(active)} cy={y(hit.oilBbl)} r="5" />
          </>
        )}
      </svg>
      {active !== null && hit && (
        <div
          className="chart-tip"
          style={{
            left: `${(x(active) / W) * 100}%`,
            transform: `translateX(${active > points.length / 2 ? "calc(-100% - 10px)" : "10px"})`,
          }}
        >
          <strong>{fmt0(hit.oilBbl)} bbl</strong>
          <br />
          {shortDate(hit.date)}
        </div>
      )}
    </div>
  );
}
