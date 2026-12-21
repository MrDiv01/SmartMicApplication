import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api";
import { Empty } from "../components/Bits";
import { useAuth } from "../context/AuthContext";
import { useCart } from "../context/CartContext";
import { money, shippingOf } from "../format";
import { fail, ok } from "../ui";

const cities = ["Bakı", "Sumqayıt", "Gəncə", "Mingəçevir", "Şəki", "Quba", "Lənkəran", "Naxçıvan"];

export default function Checkout() {
  const { user } = useAuth();
  const cart = useCart();
  const navigate = useNavigate();
  const [form, setForm] = useState({
    fullName: user?.fullName || "",
    phone: user?.phone || "",
    city: "Bakı",
    address: "",
    note: "",
    paymentMethod: "card",
    couponCode: "",
  });
  const [card, setCard] = useState({ number: "", expiry: "", cvc: "" });
  const [discount, setDiscount] = useState(0);
  const [couponNote, setCouponNote] = useState("");
  const [busy, setBusy] = useState(false);

  const shipping = shippingOf(Math.max(0, cart.subtotal - discount));
  const total = Math.max(0, cart.subtotal - discount) + shipping;

  function set(key, value) {
    setForm((current) => ({ ...current, [key]: value }));
  }

  async function applyCoupon(event) {
    event.preventDefault();
    try {
      const res = await api("/coupons/check", { method: "POST", body: { code: form.couponCode, subtotal: cart.subtotal } });
      setDiscount(res.discount);
      setCouponNote(res.description);
      ok("Kupon tətbiq olundu", `${money(res.discount)} endirim`);
    } catch (error) {
      setDiscount(0);
      setCouponNote("");
      fail(error.message);
    }
  }

  function cardOk() {
    const number = card.number.replace(/\s/g, "");
    if (!/^\d{16}$/.test(number)) return "Kart nömrəsi 16 rəqəm olmalıdır";
    if (!/^\d{2}\/\d{2}$/.test(card.expiry)) return "Bitmə tarixi AA/İİ formatında olsun";
    if (!/^\d{3}$/.test(card.cvc)) return "CVC 3 rəqəm olmalıdır";
    return "";
  }

  async function submit(event) {
    event.preventDefault();
    if (form.paymentMethod === "card") {
      const problem = cardOk();
      if (problem) {
        fail(problem);
        return;
      }
    }
    setBusy(true);
    try {
      const order = await api("/orders", {
        method: "POST",
        body: {
          fullName: form.fullName,
          phone: form.phone,
          city: form.city,
          address: form.address,
          note: form.note,
          paymentMethod: form.paymentMethod,
          couponCode: discount > 0 ? form.couponCode : "",
        },
      });
      await cart.clear();
      await ok("Sifariş qəbul olundu", `${order.number} nömrəli sifarişiniz gözləmədədir.`);
      navigate("/account");
    } catch (error) {
      fail(error.message);
    } finally {
      setBusy(false);
    }
  }

  if (!cart.loading && cart.items.length === 0) {
    return (
      <div className="container page">
        <Empty title="Sifariş üçün səbət boşdur" text="Əvvəl məhsul seçin.">
          <Link className="btn btn-primary" to="/shop">Mağaza</Link>
        </Empty>
      </div>
    );
  }

  return (
    <div className="container page checkout">
      <form onSubmit={submit} className="stack-form">
        <div className="section-head"><h1>Sifariş</h1></div>
        <div className="form-grid">
          <label className="field"><span>Ad, soyad</span><input value={form.fullName} onChange={(e) => set("fullName", e.target.value)} required /></label>
          <label className="field"><span>Telefon</span><input value={form.phone} onChange={(e) => set("phone", e.target.value)} placeholder="+994" required /></label>
          <label className="field">
            <span>Şəhər</span>
            <input list="cities" value={form.city} onChange={(e) => set("city", e.target.value)} required />
            <datalist id="cities">{cities.map((city) => <option key={city} value={city} />)}</datalist>
          </label>
          <label className="field"><span>Ünvan</span><input value={form.address} onChange={(e) => set("address", e.target.value)} required /></label>
        </div>
        <label className="field"><span>Qeyd</span><textarea rows={3} value={form.note} onChange={(e) => set("note", e.target.value)} placeholder="Qapı kodu, çatdırılma saatı" /></label>

        <h2>Ödəniş</h2>
        <div className="pay-options">
          <button type="button" className={form.paymentMethod === "card" ? "on" : ""} onClick={() => set("paymentMethod", "card")}>Kart</button>
          <button type="button" className={form.paymentMethod === "cod" ? "on" : ""} onClick={() => set("paymentMethod", "cod")}>Qapıda nağd</button>
        </div>
        {form.paymentMethod === "card" && (
          <div className="form-grid">
            <label className="field"><span>Kart nömrəsi</span><input inputMode="numeric" value={card.number} onChange={(e) => setCard({ ...card, number: e.target.value })} placeholder="ACCT-000003" /></label>
            <label className="field"><span>AA/İİ</span><input value={card.expiry} onChange={(e) => setCard({ ...card, expiry: e.target.value })} placeholder="12/28" /></label>
            <label className="field"><span>CVC</span><input value={card.cvc} onChange={(e) => setCard({ ...card, cvc: e.target.value })} placeholder="123" /></label>
          </div>
        )}
        <p className="muted">Kart məlumatı yalnız burada yoxlanılır və serverdə saxlanılmır.</p>
        <button className="btn btn-primary" disabled={busy} type="submit">{busy ? "Göndərilir..." : `Ödə və sifariş et · ${money(total)}`}</button>
      </form>

      <aside className="summary">
        <h2>Səbətiniz</h2>
        {cart.items.map((line) => (
          <div className="sum-row" key={line.productId}>
            <span>{line.product.name} × {line.quantity}</span>
            <b>{money(line.product.price * line.quantity)}</b>
          </div>
        ))}
        <form onSubmit={applyCoupon} className="coupon-row">
          <input value={form.couponCode} onChange={(e) => set("couponCode", e.target.value.toUpperCase())} placeholder="Kupon kodu" />
          <button className="btn btn-ghost" type="submit">Tətbiq et</button>
        </form>
        {couponNote && <p className="muted">{couponNote}</p>}
        <div className="sum-row"><span>Endirim</span><b>{discount ? `− ${money(discount)}` : "—"}</b></div>
        <div className="sum-row"><span>Çatdırılma</span><b>{shipping === 0 ? "Pulsuz" : money(shipping)}</b></div>
        <div className="total"><span>Cəmi</span><b>{money(total)}</b></div>
        <p className="muted">Demo kupon: SMART10 və ya MIX50</p>
      </aside>
    </div>
  );
}
