import { createContext, useContext, useEffect, useMemo, useState } from "react";
import { api } from "../api";

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [ready, setReady] = useState(false);

  useEffect(() => {
    const token = localStorage.getItem("sm_token");
    if (!token) {
      setReady(true);
      return;
    }
    api("/auth/me")
      .then(setUser)
      .catch(() => {
        localStorage.removeItem("sm_token");
        setUser(null);
      })
      .finally(() => setReady(true));
  }, []);

  async function login(email, password) {
    const guest = JSON.parse(localStorage.getItem("sm_cart") || "[]");
    const res = await api("/auth/login", { method: "POST", body: { email, password }, token: null });
    if (guest.length) {
      await api("/cart/merge", {
        method: "POST",
        token: res.token,
        body: { items: guest.map((item) => ({ productId: item.productId, quantity: item.quantity })) },
      });
      localStorage.removeItem("sm_cart");
    }
    localStorage.setItem("sm_token", res.token);
    setUser(res.user);
    return res.user;
  }

  async function register(payload) {
    const guest = JSON.parse(localStorage.getItem("sm_cart") || "[]");
    const res = await api("/auth/register", { method: "POST", body: payload, token: null });
    if (guest.length) {
      await api("/cart/merge", {
        method: "POST",
        token: res.token,
        body: { items: guest.map((item) => ({ productId: item.productId, quantity: item.quantity })) },
      });
      localStorage.removeItem("sm_cart");
    }
    localStorage.setItem("sm_token", res.token);
    setUser(res.user);
    return res.user;
  }

  function logout() {
    localStorage.removeItem("sm_token");
    setUser(null);
  }

  function updateUser(next) {
    setUser(next);
  }

  const value = useMemo(() => ({ user, ready, login, register, logout, updateUser }), [user, ready]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  return useContext(AuthContext);
}
