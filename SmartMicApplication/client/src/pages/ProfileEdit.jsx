import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../context/AuthContext";
import { fail, ok } from "../ui";

export default function ProfileEdit() {
  const { user, updateUser } = useAuth();
  const navigate = useNavigate();
  const [profile, setProfile] = useState({ fullName: user?.fullName || "", phone: user?.phone || "" });
  const [passwords, setPasswords] = useState({ current: "", next: "" });
  const [settings, setSettings] = useState({
    notifyOrders: user?.notifyOrders ?? true,
    notifyDeals: user?.notifyDeals ?? false,
    notifyStock: user?.notifyStock ?? true,
  });
  const [busy, setBusy] = useState(false);

  async function saveProfile(event) {
    event.preventDefault();
    setBusy(true);
    try {
      const next = await api("/auth/me", { method: "PUT", body: profile });
      updateUser(next);
      await ok("Profil yeniləndi");
      navigate("/account/profile");
    } catch (error) {
      fail(error.message);
    } finally {
      setBusy(false);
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

  return (
    <div className="container page account-page">
      <header className="identity">
        <div className="identity-copy">
          <p className="kicker">Hesab</p>
          <h1>Məlumatları yenilə</h1>
          <p className="muted">Ad, telefon, şifrə və bildirişləri buradan dəyişə bilərsiniz.</p>
        </div>
        <div className="identity-actions">
          <Link className="btn btn-ghost btn-sm" to="/account/profile">Geri</Link>
        </div>
      </header>

      <div className="edit-grid">
        <section className="panel account-card">
          <h2>Profil</h2>
          <form className="account-form" onSubmit={saveProfile}>
            <label className="field">
              <span>Ad, soyad</span>
              <input value={profile.fullName} onChange={(e) => setProfile({ ...profile, fullName: e.target.value })} required />
            </label>
            <label className="field">
              <span>Email</span>
              <input value={user?.email || ""} readOnly />
            </label>
            <label className="field">
              <span>Telefon</span>
              <input value={profile.phone || ""} onChange={(e) => setProfile({ ...profile, phone: e.target.value })} placeholder="+994" />
            </label>
            <button className="btn btn-primary" type="submit" disabled={busy}>{busy ? "Yadda saxlanır..." : "Yadda saxla"}</button>
          </form>
        </section>

        <section className="panel account-card">
          <h2>Şifrə</h2>
          <form className="account-form" onSubmit={savePassword}>
            <label className="field">
              <span>Cari şifrə</span>
              <input type="password" value={passwords.current} onChange={(e) => setPasswords({ ...passwords, current: e.target.value })} autoComplete="current-password" />
            </label>
            <label className="field">
              <span>Yeni şifrə</span>
              <input type="password" value={passwords.next} onChange={(e) => setPasswords({ ...passwords, next: e.target.value })} autoComplete="new-password" />
            </label>
            <p className="muted">Ən az 8 simvol. Köhnə şifrə düzgün olmalıdır.</p>
            <button className="btn btn-primary" type="submit">Şifrəni yenilə</button>
          </form>
        </section>

        <section className="panel account-card">
          <h2>Bildirişlər</h2>
          <form className="account-form" onSubmit={saveSettings}>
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
        </section>
      </div>
    </div>
  );
}
