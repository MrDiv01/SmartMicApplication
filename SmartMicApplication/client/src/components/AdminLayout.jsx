import { useEffect } from "react";
import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import Icon from "./Icons";

const links = [
  ["", "Panel", "grid"],
  ["orders", "Sifarişlər", "bag"],
  ["products", "Məhsullar", "box"],
  ["categories", "Kateqoriyalar", "grid"],
  ["banners", "Bannerlər", "image"],
  ["announcements", "Elanlar", "megaphone"],
  ["coupons", "Kuponlar", "ticket"],
  ["users", "İstifadəçilər", "users"],
];

export default function AdminLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  useEffect(() => {
    document.body.classList.add("admin-mode");
    return () => document.body.classList.remove("admin-mode");
  }, []);

  return (
    <div className="admin-shell">
      <aside className="side">
        <button type="button" className="side-brand" onClick={() => navigate("/")}>
          <img src="/logo.png" alt="SmartMix" />
        </button>
        <nav>
          {links.map(([path, label, icon]) => (
            <NavLink key={path || "home"} to={path ? `/admin/${path}` : "/admin"} end={path === ""} className="side-link">
              <Icon name={icon} size={18} />
              {label}
            </NavLink>
          ))}
        </nav>
        <div className="side-foot">
          <p>{user?.fullName}</p>
          <button type="button" onClick={() => { logout(); navigate("/"); }}>Çıxış</button>
        </div>
      </aside>
      <section className="admin-main">
        <Outlet />
      </section>
    </div>
  );
}
