import { useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { fail } from "../ui";

export default function Register() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const next = safeNext(params.get("next"));
  const [form, setForm] = useState({ fullName: "", email: "", phone: "", password: "" });
  const [busy, setBusy] = useState(false);

  function set(key, value) {
    setForm((current) => ({ ...current, [key]: value }));
  }

  async function submit(event) {
    event.preventDefault();
    setBusy(true);
    try {
      await register(form);
      navigate(next);
    } catch (error) {
      fail(error.message, "Qeydiyyat olmadı");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="auth-screen">
      <form className="auth-card" onSubmit={submit}>
        <img src="/logo.png" alt="SmartMix" />
        <h1>Qeydiyyat</h1>
        <p className="muted">Bir dəfə hesab açın, sonra sifarişləriniz burada qalsın.</p>
        <label className="field"><span>Ad, soyad</span><input value={form.fullName} onChange={(e) => set("fullName", e.target.value)} required /></label>
        <label className="field"><span>Email</span><input type="email" value={form.email} onChange={(e) => set("email", e.target.value)} required /></label>
        <label className="field"><span>Telefon</span><input value={form.phone} onChange={(e) => set("phone", e.target.value)} placeholder="+994" /></label>
        <label className="field"><span>Şifrə</span><input type="password" value={form.password} onChange={(e) => set("password", e.target.value)} minLength={8} required /></label>
        <button className="btn btn-primary" disabled={busy} type="submit">{busy ? "Yaradılır..." : "Hesab yarat"}</button>
        <p>Artıq hesabınız var? <Link to={`/login?next=${encodeURIComponent(next)}`}>Daxil ol</Link></p>
      </form>
    </div>
  );
}

function safeNext(value) {
  if (!value || !value.startsWith("/") || value.startsWith("//") || value.includes("\\")) return "/";
  return value;
}
