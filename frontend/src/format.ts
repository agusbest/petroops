const number = new Intl.NumberFormat("en-US", { maximumFractionDigits: 2 });
const whole = new Intl.NumberFormat("en-US", { maximumFractionDigits: 0 });

export const fmt = (value: number) => number.format(value);
export const fmt0 = (value: number) => whole.format(value);

/** "PlannedMaintenance" -> "Planned maintenance" */
export function label(value: string) {
  if (value === "Esp") return "ESP";
  const words = value.replace(/([a-z])([A-Z])/g, "$1 $2").toLowerCase();
  return words.charAt(0).toUpperCase() + words.slice(1);
}

export function shortDate(iso: string) {
  return new Date(`${iso}T00:00:00Z`).toLocaleDateString("en-GB", {
    day: "numeric",
    month: "short",
    timeZone: "UTC",
  });
}

/** A date at the production site (WIB), `offset` days from today. */
export function siteDate(offset = 0) {
  return new Date(Date.now() + offset * 86_400_000).toLocaleDateString("en-CA", {
    timeZone: "Asia/Jakarta",
  });
}
