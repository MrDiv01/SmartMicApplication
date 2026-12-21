import { createContext, useContext, useEffect, useState } from "react";
import { useNavigate } from "react-router-dom";
import { api } from "../api";
import { ask } from "../ui";
import { useAuth } from "./AuthContext";
import { useUi } from "./UiContext";

const WishContext = createContext(null);

export function WishProvider({ children }) {
  const { user } = useAuth();
  const ui = useUi();
  const navigate = useNavigate();
  const [ids, setIds] = useState([]);

  useEffect(() => {
    if (!user) {
      setIds([]);
      return;
    }
    api("/wishlist/ids").then(setIds).catch(() => setIds([]));
  }, [user]);

  async function toggle(product) {
    if (!user) {
      const yes = await ask("Daxil olun", "İstək siyahısı hesabınıza bağlıdır.", "Daxil ol");
      if (yes) navigate("/login?next=/wishlist");
      return;
    }
    const res = await api(`/wishlist/${product.id}`, { method: "POST" });
    setIds((prev) => (res.added ? [...new Set([...prev, product.id])] : prev.filter((id) => id !== product.id)));
    ui.toast(res.added ? "İstək siyahısına əlavə olundu" : "Siyahıdan çıxarıldı");
  }

  return (
    <WishContext.Provider value={{ ids, toggle, has: (id) => ids.includes(id) }}>
      {children}
    </WishContext.Provider>
  );
}

export function useWish() {
  return useContext(WishContext);
}
