import { useEffect, useState } from "react";
import { Link, useParams, useSearchParams } from "react-router-dom";
import { api } from "../api";
import { Empty } from "../components/Bits";
import { money, payLabel, STATUS, when } from "../format";
import { fail } from "../ui";

export default function OrderDetail() {
  const { id } = useParams();
  const [params] = useSearchParams();
  const [order, setOrder] = useState(null);
  const [error, setError] = useState("");
  const [paying, setPaying] = useState(false);

  useEffect(() => {
    setOrder(null);
    setError("");
    api(`/orders/${id}`)
      .then(async (loaded) => {
        if (params.get("pay") === "cancel" && loaded.paymentStatus === "unpaid" && loaded.status !== "Cancelled") {
          try {
            setOrder(await api(`/orders/${id}/cancel-unpaid`, { method: "POST" }));
            return;
          } catch (err) {
            fail(err.message);
          }
        }
        setOrder(loaded);
      })
      .catch((err) => setError(err.message));
  }, [id, params]);

  if (error) {
    return (
      <div className="container page">
        <Empty title="Sifariş tapılmadı" text={error}>
          <Link className="btn btn-primary" to="/account/orders">Sifarişlərim</Link>
        </Empty>
      </div>
    );
  }

  if (!order) {
    return (
      <div className="container page">
        <p className="muted">Yüklənir...</p>
      </div>
    );
  }

  return (
    <div className="container page account-page">
      <header className="identity">
        <div className="identity-copy">
          <p className="kicker">Sifariş</p>
          <h1>{order.number}</h1>
          <p className="muted">{when(order.createdAt)}</p>
        </div>
        <div className="identity-actions">
          <span className={`pill ${order.status}`}>{STATUS[order.status] || order.status}</span>
          {order.paymentStatus === "paid" && (
            <Link className="btn btn-primary btn-sm" to={`/account/orders/${order.id}/receipt`}>Çeki göstər</Link>
          )}
          <Link className="btn btn-ghost btn-sm" to="/account/orders">Geri</Link>
        </div>
      </header>

      <div className="order-detail">
        <section className="panel order-detail-items">
          <h2>Məhsullar</h2>
          <div className="lines">
            {order.items.map((item) => {
              const body = (
                <>
                  <span className="line-media">
                    {item.imageUrl && <img src={item.imageUrl} alt={item.productName} />}
                  </span>
                  <div>
                    <b>{item.productName}</b>
                    <p className="muted">{money(item.unitPrice)} × {item.quantity}</p>
                  </div>
                  <b>{money(item.unitPrice * item.quantity)}</b>
                </>
              );
              return item.slug ? (
                <Link className="line order-product" key={`${item.productId}-${item.productName}`} to={`/product/${item.slug}`}>
                  {body}
                </Link>
              ) : (
                <article className="line order-product" key={`${item.productId}-${item.productName}`}>
                  {body}
                </article>
              );
            })}
          </div>
        </section>

        <aside className="summary">
          <h2>Çatdırılma</h2>
          <p>{order.fullName}</p>
          <p className="muted">{order.phone}</p>
          <p>{order.city}, {order.address}</p>
          {order.note && <p className="muted">{order.note}</p>}
          <p className="muted">{payLabel(order)}{order.couponCode ? ` · ${order.couponCode}` : ""}</p>
          {(params.get("pay") === "cancel" || order.status === "Cancelled") && order.paymentStatus === "unpaid" && (
            <p className="muted">Kart ödənişi tamamlanmadı. Məhsullar səbətə qaytarıldı.</p>
          )}
          {order.paymentMethod === "card" && order.paymentStatus === "unpaid" && order.status !== "Cancelled" && (
            <button
              className="btn btn-primary"
              type="button"
              disabled={paying}
              onClick={async () => {
                setPaying(true);
                try {
                  const res = await api(`/orders/${order.id}/pay`, { method: "POST" });
                  window.location.assign(res.checkoutUrl);
                } catch (err) {
                  fail(err.message);
                  setPaying(false);
                }
              }}
            >
              {paying ? "Açılır..." : "Kartla ödə"}
            </button>
          )}
          <div className="sum-row"><span>Ara cəm</span><b>{money(order.subtotal)}</b></div>
          <div className="sum-row"><span>Endirim</span><b>{order.discount ? `− ${money(order.discount)}` : "—"}</b></div>
          <div className="sum-row"><span>Çatdırılma</span><b>{order.shipping === 0 ? "Pulsuz" : money(order.shipping)}</b></div>
          <div className="total"><span>Cəmi</span><b>{money(order.total)}</b></div>
        </aside>
      </div>
    </div>
  );
}
