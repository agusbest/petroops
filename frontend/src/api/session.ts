import type { Session } from "../types";

const KEY = "petroops.session";
const NOTICE_KEY = "petroops.demoNoticeSeen";

/** The "sample data" notice is shown once after every sign-in. */
export function demoNoticeSeen(): boolean {
  try {
    return sessionStorage.getItem(NOTICE_KEY) === "1";
  } catch {
    return true;
  }
}

export function markDemoNoticeSeen() {
  try {
    sessionStorage.setItem(NOTICE_KEY, "1");
  } catch {
    /* storage unavailable: the notice simply shows again next time */
  }
}

export function getSession(): Session | null {
  try {
    return JSON.parse(localStorage.getItem(KEY) ?? "null");
  } catch {
    return null;
  }
}

export function saveSession(session: Session) {
  localStorage.setItem(KEY, JSON.stringify(session));
  try {
    sessionStorage.removeItem(NOTICE_KEY);
  } catch {
    /* ignore */
  }
}

export function clearSession() {
  localStorage.removeItem(KEY);
}
