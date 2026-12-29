import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api";
import { Empty } from "../components/Bits";
import { money, STATUS, when } from "../format";

export default function Orders() {
  const [orders, setOrders] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    api("/orders")
      .then(setOrders)
      .catch(() => setOrders([]))
      .finally(() => setLoading(false));
  }, []);

  return (
    <div className="container page account-page">
      <header className="identity">
        <div className="identity-copy">
          <p className="kicker">Hesab</p>
          <h1>Sifarişlərim</h1>
          <p className="muted">Sifarişin üzərinə klikləyib məhsulları tam görə bilərsiniz.</p>
        </div>
      </header>

      <section className="panel orders-card orders-page">
        <div className="orders-head">
          <h2>Sifarişlər</h2>
          <span>{orders.length}</span>
        </div>
        {loading && <p className="muted">Yüklənir...</p>}
        {!loading && orders.length === 0 && (
          <Empty title="Hələ sifariş yoxdur" text="Mağazadan məhsul seçib sifariş verə bilərsiniz.">
            <Link className="btn btn-primary" to="/shop">Mağaza</Link>
          </Empty>
        )}
        <div className="order-list">
          {orders.map((order) => {
            const cover = order.items[0];
            return (
              <Link key={order.id} to={`/account/orders/${order.id}`} className="order-card order-link">
                <span className="order-row">
                  <span className="order-thumb">
                    {cover?.imageUrl && <img src={cover.imageUrl} alt="" />}
                  </span>
                  <span className="order-meta">
                    <b>{order.number}</b>
                    <small>{when(order.createdAt)} · {order.items.length} məhsul</small>
                  </span>
                  <span className={`pill ${order.status}`}>{STATUS[order.status] || order.status}</span>
                  <b className="order-sum">{money(order.total)}</b>
                </span>
              </Link>
            );
          })}
        </div>
      </section>
    </div>
  );
}
