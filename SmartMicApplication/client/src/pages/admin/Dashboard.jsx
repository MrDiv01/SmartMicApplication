import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../../api";
import { money, STATUS, when } from "../../format";

export default function Dashboard() {
  const [data, setData] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    api("/admin/stats").then(setData).catch((err) => setError(err.message));
  }, []);

  return (
    <div className="admin-page">
      <div className="section-head">
        <div>
          <p className="kicker">SmartMix</p>
          <h1>İdarə paneli</h1>
        </div>
        <Link className="btn btn-ghost" to="/">Mağazaya qayıt</Link>
      </div>
      {error && <p className="muted">{error}</p>}
      {!data && !error && <div className="stat-grid">{Array.from({ length: 4 }).map((_, i) => <div className="skel" key={i} />)}</div>}
      {data && (
        <>
          <div className="stat-grid">
            <article className="stat"><span>Gəlir</span><b>{money(data.revenue)}</b></article>
            <article className="stat"><span>Bu gün</span><b>{data.todayOrders}</b></article>
            <article className="stat"><span>Gözləyən</span><b>{data.pending}</b></article>
            <article className="stat"><span>Aktiv məhsul</span><b>{data.productCount}</b></article>
            <article className="stat"><span>Müştəri</span><b>{data.customers}</b></article>
          </div>
          <div className="admin-split">
            <section className="panel">
              <h2>Son sifarişlər</h2>
              {data.recent.map((order) => {
                const cover = order.items[0];
                return (
                  <Link key={order.id} to="/admin/orders" className="recent-order">
                    <span className="order-thumb">
                      {cover?.imageUrl && <img src={cover.imageUrl} alt="" />}
                    </span>
                    <span className="recent-copy">
                      <b>{order.number}</b>
                      <small>{order.customerName}</small>
                    </span>
                    <span className={`pill ${order.status}`}>{STATUS[order.status]}</span>
                    <b>{money(order.total)}</b>
                  </Link>
                );
              })}
              <p className="muted">{data.recent[0] ? when(data.recent[0].createdAt) : ""}</p>
            </section>
            <section className="panel">
              <h2>Azalan stok</h2>
              {data.lowStock.length === 0 && <p className="muted">Stok rahatdır.</p>}
              {data.lowStock.map((item) => (
                <div className="sum-row" key={item.id}>
                  <span>{item.name}</span>
                  <b>{item.stock} ədəd</b>
                </div>
              ))}
            </section>
          </div>
        </>
      )}
    </div>
  );
}
