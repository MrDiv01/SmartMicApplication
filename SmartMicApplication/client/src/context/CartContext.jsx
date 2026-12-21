import { createContext, useContext, useEffect, useMemo, useState } from "react";
import { api } from "../api";
import { snapshot } from "../format";
import { useAuth } from "./AuthContext";

const CartContext = createContext(null);

function guestLines() {
  try {
    return JSON.parse(localStorage.getItem("sm_cart") || "[]");
  } catch {
    return [];
  }
}

export function CartProvider({ children }) {
  const { user } = useAuth();
  const [items, setItems] = useState(guestLines);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    let live = true;
    if (!user) {
      setItems(guestLines());
      return undefined;
    }
    setLoading(true);
    api("/cart")
      .then((data) => {
        if (live) setItems(data.items || []);
      })
      .catch(() => {
        if (live) setItems([]);
      })
      .finally(() => {
        if (live) setLoading(false);
      });
    return () => {
      live = false;
    };
  }, [user]);

  useEffect(() => {
    if (!user) localStorage.setItem("sm_cart", JSON.stringify(items));
  }, [items, user]);

  async function add(product, quantity = 1) {
    if (product.stock < 1) throw new Error("Məhsul tükənib");
    if (!user) {
      setItems((prev) => {
        const existing = prev.find((line) => line.productId === product.id);
        const nextQty = (existing?.quantity || 0) + quantity;
        if (nextQty > product.stock) throw new Error("Stok kifayət etmir");
        if (!existing) {
          return [...prev, { productId: product.id, quantity, product: snapshot(product) }];
        }
        return prev.map((line) => (line.productId === product.id ? { ...line, quantity: nextQty, product: snapshot(product) } : line));
      });
      return;
    }
    const data = await api("/cart", { method: "POST", body: { productId: product.id, quantity } });
    setItems(data.items || []);
  }

  async function setQty(productId, quantity, stock) {
    if (!user) {
      setItems((prev) => {
        if (quantity <= 0) return prev.filter((line) => line.productId !== productId);
        if (stock && quantity > stock) throw new Error("Stok kifayət etmir");
        return prev.map((line) => (line.productId === productId ? { ...line, quantity } : line));
      });
      return;
    }
    const data = await api(`/cart/${productId}`, { method: "PUT", body: { quantity } });
    setItems(data.items || []);
  }

  async function remove(productId) {
    if (!user) {
      setItems((prev) => prev.filter((line) => line.productId !== productId));
      return;
    }
    const data = await api(`/cart/${productId}`, { method: "DELETE" });
    setItems(data.items || []);
  }

  async function clear() {
    if (!user) {
      setItems([]);
      return;
    }
    const data = await api("/cart", { method: "DELETE" });
    setItems(data.items || []);
  }

  const count = items.reduce((sum, line) => sum + line.quantity, 0);
  const subtotal = items.reduce((sum, line) => sum + Number(line.product.price) * line.quantity, 0);
  const value = useMemo(
    () => ({ items, count, subtotal, loading, add, setQty, remove, clear }),
    [items, count, subtotal, loading]
  );

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCart() {
  return useContext(CartContext);
}
