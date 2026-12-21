import { Link } from "react-router-dom";
import { Empty, Qty } from "../components/Bits";
import { useAuth } from "../context/AuthContext";
import { useCart } from "../context/CartContext";
import { useUi } from "../context/UiContext";
import { FREE_SHIP, money, shippingOf } from "../format";
import { fail } from "../ui";

export default function CartPage() {
  const cart = useCart();
  const { user } = useAuth();
  const ui = useUi();
  const shipping = shippingOf(cart.subtotal);
  const total = cart.subtotal + shipping;

  async function change(line, quantity) {
    try {
      await cart.setQty(line.productId, quantity, line.product.stock);
    } catch (error) {
      fail(error.message);
    }
  }

  if (cart.items.length === 0) {
    return (
      <div className="container page">
        <Empty title="Səbət boşdur" text="Kataloqdan bir şey seçin, sonra buradan sifarişə keçin.">
          <Link className="btn btn-primary" to="/shop">Mağazaya keç</Link>
        </Empty>
      </div>
    );
  }

  return (
    <div className="container page cart-layout">
      <div>
        <div className="section-head">
          <h1>Səbət</h1>
          <button type="button" className="text-link" onClick={() => cart.clear()}>Təmizlə</button>
        </div>
        <div className="lines">
          {cart.items.map((line) => (
            <article className="line" key={line.productId}>
              <Link to={`/product/${line.product.slug}`} className="line-media">
                <img src={line.product.imageUrl} alt="" />
              </Link>
              <div>
                <p className="brand-line">{line.product.brand}</p>
                <Link to={`/product/${line.product.slug}`}><b>{line.product.name}</b></Link>
                <p className="muted">{money(line.product.price)}</p>
              </div>
              <Qty value={line.quantity} max={line.product.stock || 99} onChange={(quantity) => change(line, quantity)} />
              <b>{money(line.product.price * line.quantity)}</b>
              <button type="button" className="text-link" onClick={() => { cart.remove(line.productId); ui.toast("Səbətdən çıxarıldı"); }}>Sil</button>
            </article>
          ))}
        </div>
      </div>
      <aside className="summary">
        <h2>Yekun</h2>
        <div className="sum-row"><span>Ara cəm</span><b>{money(cart.subtotal)}</b></div>
        <div className="sum-row"><span>Çatdırılma</span><b>{shipping === 0 ? "Pulsuz" : money(shipping)}</b></div>
        {shipping > 0 && <p className="muted">Pulsuz çatdırılmaya {money(FREE_SHIP - cart.subtotal)} qalıb.</p>}
        <div className="total"><span>Cəmi</span><b>{money(total)}</b></div>
        {user ? (
          <Link className="btn btn-primary" to="/checkout">Sifarişi rəsmiləşdir</Link>
        ) : (
          <Link className="btn btn-primary" to="/login?next=/checkout">Daxil ol və al</Link>
        )}
        {!user && <p className="muted">Almaq üçün qeydiyyat və ya giriş lazımdır. Səbət sizdə qalır.</p>}
      </aside>
    </div>
  );
}
