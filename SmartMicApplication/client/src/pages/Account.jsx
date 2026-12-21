import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../context/AuthContext";
import { money, STATUS, when } from "../format";
import { fail, ok } from "../ui";

export default function Account() {
  const { user, updateUser, logout } = useAuth();
  const [orders, setOrders] = useState([]);
  const [tab, setTab] = useState("profile");
  const [profile, setProfile] = useState({ fullName: user?.fullName || "", phone: user?.phone || "" });
  const [passwords, setPasswords] = useState({ current: "", next: "" });
  const [settings, setSettings] = useState({
    notifyOrders: user?.notifyOrders ?? true,
    notifyDeals: user?.notifyDeals ?? false,
    notifyStock: user?.notifyStock ?? true,
  });
  const [open, setOpen] = useState(null);

  useEffect(() => {
    api("/orders").then(setOrders).catch(() => setOrders([]));
  }, []);

  async function saveProfile(event) {
    event.preventDefault();
    try {
      const next = await api("/auth/me", { method: "PUT", body: profile });
      updateUser(next);
      ok("Profil yeniləndi");
    } catch (error) {
      fail(error.message);
    }
  }

  async function saveSettings(event) {
    event.preventDefault();
    try {
      const next = await api("/auth/settings", { method: "PUT", body: settings });
      updateUser(next);
      ok("Parametrlər yadda saxlandı");
    } catch (error) {
      fail(error.message);
    }
  }

  async function savePassword(event) {
    event.preventDefault();
    try {
      await api("/auth/password", { method: "PUT", body: passwords });
      setPasswords({ current: "", next: "" });
      ok("Şifrə yeniləndi");
    } catch (error) {
      fail(error.message);
    }
  }

  const initials = (user?.fullName || "S").trim().charAt(0).toUpperCase();

  return (
    <div className="container page account-page">
      <header className="identity">
        <div className="avatar" aria-hidden="true">{initials}</div>
        <div className="identity-copy">
          <p className="kicker">Hesab</p>
          <h1>{user?.fullName}</h1>
          <p className="muted">{user?.email}{user?.phone ? ` · ${user.phone}` : ""}</p>
        </div>
        <div className="identity-actions">
          {user?.role === "Admin" && <Link className="btn btn-ghost btn-sm" to="/admin">Admin panel</Link>}
          <button type="button" className="btn btn-ghost btn-sm" onClick={logout}>Çıxış</button>
        </div>
      </header>

      <div className="account-grid">
        <section className="panel account-card">
          <div className="seg" role="tablist">
            <button type="button" className={tab === "profile" ? "on" : ""} onClick={() => setTab("profile")}>Profil</button>
            <button type="button" className={tab === "password" ? "on" : ""} onClick={() => setTab("password")}>Şifrə</button>
            <button type="button" className={tab === "settings" ? "on" : ""} onClick={() => setTab("settings")}>Parametrlər</button>
          </div>

          {tab === "profile" ? (
            <form className="account-form" onSubmit={saveProfile}>
              <label className="field">
                <span>Ad, soyad</span>
                <input value={profile.fullName} onChange={(e) => setProfile({ ...profile, fullName: e.target.value })} />
              </label>
              <label className="field">
                <span>Email</span>
                <input value={user?.email || ""} readOnly />
              </label>
              <label className="field">
                <span>Telefon</span>
                <input value={profile.phone || ""} onChange={(e) => setProfile({ ...profile, phone: e.target.value })} placeholder="+994" />
              </label>
              <button className="btn btn-primary" type="submit">Yadda saxla</button>
            </form>
          ) : tab === "settings" ? (
            <form className="account-form" onSubmit={saveSettings}>
              <p className="settings-kicker">Bildirişlər</p>
              <label className="setting-row">
                <span>
                  <b>Sifariş statusu</b>
                  <small>Status dəyişəndə email göndərilsin</small>
                </span>
                <input className="switch" type="checkbox" checked={settings.notifyOrders} onChange={(e) => setSettings({ ...settings, notifyOrders: e.target.checked })} />
              </label>
              <label className="setting-row">
                <span>
                  <b>Kampaniyalar</b>
                  <small>Endirim və yeni məhsullar</small>
                </span>
                <input className="switch" type="checkbox" checked={settings.notifyDeals} onChange={(e) => setSettings({ ...settings, notifyDeals: e.target.checked })} />
              </label>
              <label className="setting-row">
                <span>
                  <b>Stok xəbərdarlığı</b>
                  <small>Seçilmiş məhsul yenidən satışda olanda</small>
                </span>
                <input className="switch" type="checkbox" checked={settings.notifyStock} onChange={(e) => setSettings({ ...settings, notifyStock: e.target.checked })} />
              </label>
              <button className="btn btn-primary" type="submit">Yadda saxla</button>
            </form>
          ) : (
            <form className="account-form" onSubmit={savePassword}>
              <label className="field">
                <span>Cari şifrə</span>
                <input type="password" value={passwords.current} onChange={(e) => setPasswords({ ...passwords, current: e.target.value })} autoComplete="current-password" />
              </label>
              <label className="field">
                <span>Yeni şifrə</span>
                <input type="password" value={passwords.next} onChange={(e) => setPasswords({ ...passwords, next: e.target.value })} autoComplete="new-password" />
              </label>
              <p className="muted">Ən az 6 simvol. Köhnə şifrə düzgün olmalıdır.</p>
              <button className="btn btn-primary" type="submit">Şifrəni yenilə</button>
            </form>
          )}
        </section>

        <section className="panel orders-card">
          <div className="orders-head">
            <h2>Sifarişlər</h2>
            <span>{orders.length}</span>
          </div>
          {orders.length === 0 && <p className="muted">Hələ sifariş yoxdur.</p>}
          <div className="order-list">
            {orders.map((order) => {
              const cover = order.items[0];
              return (
                <article key={order.id} className={open === order.id ? "order-card open" : "order-card"}>
                  <button type="button" className="order-row" onClick={() => setOpen(open === order.id ? null : order.id)}>
                    <span className="order-thumb">
                      {cover?.imageUrl && <img src={cover.imageUrl} alt="" />}
                    </span>
                    <span className="order-meta">
                      <b>{order.number}</b>
                      <small>{when(order.createdAt)}</small>
                    </span>
                    <span className={`pill ${order.status}`}>{STATUS[order.status] || order.status}</span>
                    <b className="order-sum">{money(order.total)}</b>
                  </button>
                  {open === order.id && (
                    <div className="order-body">
                      {order.items.map((item) => (
                        <div className="sum-row" key={`${item.productId}-${item.productName}`}>
                          <span>{item.productName} × {item.quantity}</span>
                          <b>{money(item.unitPrice * item.quantity)}</b>
                        </div>
                      ))}
                      <p>{order.city}, {order.address}</p>
                      <p className="muted">{order.paymentMethod === "cod" ? "Qapıda nağd" : "Kart"}{order.couponCode ? ` · ${order.couponCode}` : ""}</p>
                    </div>
                  )}
                </article>
              );
            })}
          </div>
        </section>
      </div>
    </div>
  );
}
