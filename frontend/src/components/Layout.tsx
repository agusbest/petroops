import { Navigate, NavLink, Outlet, useNavigate } from "react-router-dom";
import { clearSession, getSession } from "../api/session";
import DemoNotice from "./DemoNotice";

const links = [
  { to: "/", text: "Dashboard" },
  { to: "/reports", text: "Daily reports" },
  { to: "/allocation", text: "Allocation" },
  { to: "/wells", text: "Wells" },
];

export default function Layout() {
  const navigate = useNavigate();
  const session = getSession();

  if (!session) return <Navigate to="/login" replace />;

  function logout() {
    clearSession();
    navigate("/login");
  }

  return (
    <>
      <header className="topbar">
        <div className="container-xl topbar-inner">
          <span className="brand">
            <img src="/favicon.svg" alt="" width="26" height="26" /> PetroOps
          </span>
          <nav aria-label="Main">
            {links.map((link) => (
              <NavLink key={link.to} to={link.to} end={link.to === "/"}>
                {link.text}
              </NavLink>
            ))}
          </nav>
          <div className="account">
            <span>
              {session.fullName} <small>({session.role})</small>
            </span>
            <button type="button" className="btn btn-sm btn-outline-light" onClick={logout}>
              Log out
            </button>
          </div>
        </div>
      </header>
      <main className="container-xl py-4">
        <Outlet />
      </main>
      <DemoNotice />
    </>
  );
}
