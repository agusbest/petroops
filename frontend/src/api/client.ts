import axios from "axios";
import { clearSession, getSession } from "./session";

const api = axios.create({
  baseURL: `${import.meta.env.VITE_API_URL ?? ""}/api`,
});

api.interceptors.request.use((config) => {
  const token = getSession()?.token;
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(undefined, (error) => {
  // An expired session goes back to login. A wrong password stays on the form.
  if (error.response?.status === 401 && getSession()) {
    clearSession();
    window.location.assign("/login");
  }
  return Promise.reject(error);
});

/** Turns an API ProblemDetails response into one readable message. */
export function errorMessage(error: unknown): string {
  if (!axios.isAxiosError(error)) return "Something went wrong.";
  if (!error.response) return "The server cannot be reached.";
  if (error.response.status === 429) return "Too many attempts. Wait a minute and try again.";

  const problem = error.response.data as {
    detail?: string;
    errors?: Record<string, string[]>;
  };
  const fieldErrors = Object.values(problem?.errors ?? {}).flat();
  return fieldErrors.join(" ") || problem?.detail || "Something went wrong.";
}

export default api;
