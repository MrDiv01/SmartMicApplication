import { Link } from "react-router-dom";
import { useAuth } from "../context/AuthContext";

export default function Profile() {
  const { user, logout } = useAuth();
  const initials = (user?.fullName || "S").trim().charAt(0).toUpperCase();

  return (
    <div className="container page account-page">
      <header className="identity">
        <div className="avatar" aria-hidden="true">{initials}</div>
        <div className="identity-copy">
          <p className="kicker">Hesab</p>
          <h1>Məlumatlarım</h1>
          <p className="muted">{user?.email}</p>
        </div>
        <div className="identity-actions">
          <Link className="btn btn-primary btn-sm" to="/account/profile/edit">Yenilə</Link>
          {user?.role === "Admin" && <Link className="btn btn-ghost btn-sm" to="/admin">Admin panel</Link>}
          <button type="button" className="btn btn-ghost btn-sm" onClick={logout}>Çıxış</button>
        </div>
      </header>

      <section className="panel profile-card">
        <div className="profile-head">
          <h2>Profil</h2>
        </div>
        <dl className="profile-list">
          <div>
            <dt>Ad, soyad</dt>
            <dd>{user?.fullName}</dd>
          </div>
          <div>
            <dt>Email</dt>
            <dd>{user?.email}</dd>
          </div>
          <div>
            <dt>Telefon</dt>
            <dd>{user?.phone || "—"}</dd>
          </div>
        </dl>
      </section>
    </div>
  );
}
