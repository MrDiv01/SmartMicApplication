import { useEffect, useState } from "react";
import { api } from "../../api";
import { Modal } from "../../components/Bits";
import { money, payLabel, STATUS, STATUS_ORDER, when } from "../../format";
import { ask, fail, ok } from "../../ui";

export default function AdminOrders() {
  const [status, setStatus] = useState("");
  const [orders, setOrders] = useState([]);
  const [current, setCurrent] = useState(null);

  function load(next = status) {
    const query = next ? `?status=${next}` : "";
    api(`/admin/orders${query}`).then(setOrders).catch((error) => fail(error.message));
  }

  useEffect(() => { load(status); }, [status]);

  async function change(order, next) {
    if (next === order.status) return;
    const yes = await ask(order.number, `Status: ${STATUS[order.status]} → ${STATUS[next]}`, "Yenilə");
    if (!yes) return;
    try {
      await api(`/admin/orders/${order.id}/status`, { method: "PATCH", body: { status: next } });
      ok("Status yeniləndi");
      load();
      setCurrent((item) => item && item.id === order.id ? { ...item, status: next } : item);
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head">
        <h1>Sifarişlər</h1>
        <div className="chip-row">
          <button type="button" className={!status ? "on" : ""} onClick={() => setStatus("")}>Hamısı</button>
          {STATUS_ORDER.map((item) => (
            <button type="button" key={item} className={status === item ? "on" : ""} onClick={() => setStatus(item)}>{STATUS[item]}</button>
          ))}
        </div>
      </div>
      <div className="table-wrap">
        <table>
          <thead>
            <tr><th>Şəkil</th><th>Nömrə</th><th>Müştəri</th><th>Tarix</th><th>Ödəniş</th><th>Məbləğ</th><th>Status</th></tr>
          </thead>
          <tbody>
            {orders.map((order) => (
              <tr key={order.id} onClick={() => setCurrent(order)}>
                <td>
                  <span className="order-thumbs">
                    {order.items.slice(0, 3).map((item, index) => (
                      item.imageUrl
                        ? <img key={`${item.productId}-${index}`} src={item.imageUrl} alt="" />
                        : <span key={`${item.productId}-${index}`} />
                    ))}
                  </span>
                </td>
                <td>{order.number}</td>
                <td>{order.customerName}<div className="muted">{order.phone}</div></td>
                <td>{when(order.createdAt)}</td>
                <td>{payLabel(order)}</td>
                <td>{money(order.total)}</td>
                <td><span className={`pill ${order.status}`}>{STATUS[order.status]}</span></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Modal open={!!current} title={current?.number || ""} onClose={() => setCurrent(null)} wide>
        {current && (
          <div className="stack-form">
            <p>{current.fullName} · {current.phone}</p>
            <p>{current.city}, {current.address}</p>
            <p className="muted">{payLabel(current)}</p>
            {current.paymentMethod === "card" && current.paymentStatus !== "paid" && current.status !== "Cancelled" && (
              <p className="muted">Kart ödənişi tamamlanmayıb. Bu sifariş icra olunmamalıdır.</p>
            )}
            {current.note && <p className="muted">{current.note}</p>}
            {current.items.map((item) => (
              <div className="admin-line" key={`${item.productId}-${item.productName}`}>
                <span className="order-thumb">
                  {item.imageUrl && <img src={item.imageUrl} alt="" />}
                </span>
                <span>{item.productName}<small> × {item.quantity}</small></span>
                <b>{money(item.unitPrice * item.quantity)}</b>
              </div>
            ))}
            <div className="sum-row"><span>Endirim</span><b>{money(current.discount)}</b></div>
            <div className="sum-row"><span>Çatdırılma</span><b>{money(current.shipping)}</b></div>
            <div className="total"><span>Cəmi</span><b>{money(current.total)}</b></div>
            <label className="field">
              <span>Statusu dəyiş</span>
              <select value={current.status} onChange={(event) => change(current, event.target.value)}>
                {STATUS_ORDER.filter((item) => {
                  if (item === "AwaitingPayment") return current.status === "AwaitingPayment";
                  if (current.paymentMethod === "card" && current.paymentStatus !== "paid")
                    return item === current.status || item === "Cancelled";
                  return true;
                }).map((item) => <option key={item} value={item}>{STATUS[item]}</option>)}
              </select>
            </label>
          </div>
        )}
      </Modal>
    </div>
  );
}
