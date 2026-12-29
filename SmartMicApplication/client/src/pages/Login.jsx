import { useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { useAuth } from "../context/AuthContext";
import { fail } from "../ui";

export default function Login() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [params] = useSearchParams();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const next = safeNext(params.get("next"));

  async function submit(event) {
    event.preventDefault();
    setBusy(true);
    try {
      const user = await login(email, password);
      navigate(user.role === "Admin" && next === "/" ? "/admin" : next);
    } catch (error) {
      fail(error.message, "Giriş olmadı");
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="auth-screen">
      <form className="auth-card" onSubmit={submit}>
        <img src="/logo.png" alt="SmartMix" />
        <h1>Daxil ol</h1>
        <p className="muted">Alış-veriş və sifariş izləmə hesabla açılır.</p>
        <label className="field"><span>Email</span><input type="email" value={email} onChange={(e) => setEmail(e.target.value)} required /></label>
        <label className="field"><span>Şifrə</span><input type="password" value={password} onChange={(e) => setPassword(e.target.value)} required /></label>
        <button className="btn btn-primary" disabled={busy} type="submit">{busy ? "Yoxlanılır..." : "Daxil ol"}</button>
        <p>Hesabınız yoxdur? <Link to={`/register?next=${encodeURIComponent(next)}`}>Qeydiyyat</Link></p>
        {!import.meta.env.PROD && (
          <div className="demo-box">
            <p>Müştəri: demo@smartmix.az · Demo123!</p>
            <p>Admin: admin@smartmix.az · Admin123!</p>
          </div>
        )}
      </form>
    </div>
  );
}

function safeNext(value) {
  if (!value || !value.startsWith("/") || value.startsWith("//") || value.includes("\\")) return "/";
  return value;
}
