// Base URL of the API.
// - Local development: leave VITE_API_BASE_URL empty; Vite proxies "/api" to the backend.
// - Deployed: set VITE_API_BASE_URL to the API origin (e.g. https://stock-api.example.com).
const origin = (import.meta.env.VITE_API_BASE_URL ?? "").replace(/\/+$/, "");

export const API_URL = `${origin}/api`;

// Optional showcase accounts shown on the sign-in page. Their credentials are public by design:
// leave the variables empty to hide the section (they must match the API's DEMO_* settings).
export interface DemoAccount {
  role: "Admin" | "Staff";
  email: string;
  password: string;
}

const demoAccount = (role: DemoAccount["role"], email?: string, password?: string): DemoAccount[] =>
  email && password ? [{ role, email, password }] : [];

export const DEMO_ACCOUNTS: DemoAccount[] = [
  ...demoAccount("Admin", import.meta.env.VITE_DEMO_ADMIN_EMAIL, import.meta.env.VITE_DEMO_ADMIN_PASSWORD),
  ...demoAccount("Staff", import.meta.env.VITE_DEMO_STAFF_EMAIL, import.meta.env.VITE_DEMO_STAFF_PASSWORD),
];
