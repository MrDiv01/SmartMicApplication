import { useEffect, useState } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { api } from "../api";
import AddressPicker from "../components/AddressPicker";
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
  const [params] = useSearchParams();
  const [form, setForm] = useState({
    fullName: user?.fullName || "",
    phone: user?.phone || "",
    city: "Bakı",
    address: "",
    note: "",
    couponCode: "",
  });
  const [discount, setDiscount] = useState(0);
  const [couponNote, setCouponNote] = useState("");
  const [busy, setBusy] = useState(false);
  const [pay, setPay] = useState("cod");
  const [cardReady, setCardReady] = useState(false);

  useEffect(() => {
    api("/payments/config").then((cfg) => setCardReady(!!cfg.cardEnabled)).catch(() => setCardReady(false));
  }, []);

  const shipping = shippingOf(cart.items);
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

  async function submit(event) {
    event.preventDefault();
    setBusy(true);
    try {
      const res = await api("/orders", {
        method: "POST",
        body: {
          fullName: form.fullName,
          phone: form.phone,
          city: form.city,
          address: form.address,
          note: form.note,
          paymentMethod: pay,
          couponCode: discount > 0 ? form.couponCode : "",
        },
      });
      await cart.clear();
      if (res.checkoutUrl) {
        window.location.assign(res.checkoutUrl);
        return;
      }
      await ok("Sifariş qəbul olundu", `${res.order.number} nömrəli sifarişiniz gözləmədədir.`);
      navigate("/account/orders");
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
        </div>
        <AddressPicker
          city={form.city}
          value={form.address}
          onAddress={(address) => set("address", address)}
          onCity={(city) => set("city", city)}
        />
        <label className="field"><span>Qeyd</span><textarea rows={3} value={form.note} onChange={(e) => set("note", e.target.value)} placeholder="Qapı kodu, çatdırılma saatı" /></label>

        <h2>Ödəniş</h2>
        {params.get("cancelled") === "1" && <p className="muted">Kart ödənişi dayandırıldı. Yenidən cəhd edə bilərsiniz.</p>}
        <div className="pay-options">
          <button type="button" className={pay === "cod" ? "on" : ""} onClick={() => setPay("cod")}>Qapıda nağd</button>
          <button type="button" className={pay === "card" ? "on" : ""} onClick={() => setPay("card")}>Kart</button>
        </div>
        <p className="muted">
          {pay === "card"
            ? (cardReady ? "Kart məlumatları Stripe-in təhlükəsiz səhifəsində daxil edilir." : "Kart ödənişi üçün Stripe açarları gözlənilir.")
            : "Ödəniş qapıda nağd şəkildə alınır."}
        </p>
        <button className="btn btn-primary" disabled={busy} type="submit">
          {busy ? "Göndərilir..." : pay === "card" ? `Kartla ödə · ${money(total)}` : `Sifariş et · ${money(total)}`}
        </button>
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
