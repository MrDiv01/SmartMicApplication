import { money, payLabel, when } from "../format";

export default function Receipt({ order }) {
  const paidAt = order.paidAt || order.createdAt;

  return (
    <article className="receipt">
      <header className="receipt-head">
        <img src="/logo.png" alt="SmartMix" />
        <div className="receipt-title">
          <p className="kicker">Ödəniş qəbzi</p>
          <h1>Çek</h1>
        </div>
        <span className="receipt-paid">Ödənilib</span>
      </header>

      <dl className="receipt-meta">
        <div><dt>Sifariş</dt><dd>{order.number}</dd></div>
        <div><dt>Ödəniş tarixi</dt><dd>{when(paidAt)}</dd></div>
        <div><dt>Ödəniş üsulu</dt><dd>{payLabel(order)}</dd></div>
        <div><dt>Müştəri</dt><dd>{order.fullName}</dd></div>
        <div><dt>Telefon</dt><dd>{order.phone}</dd></div>
        <div className="receipt-address"><dt>Ünvan</dt><dd>{order.city}, {order.address}</dd></div>
      </dl>

      <table className="receipt-table">
        <thead>
          <tr>
            <th>Məhsul</th>
            <th>Say</th>
            <th>Qiymət</th>
            <th>Məbləğ</th>
          </tr>
        </thead>
        <tbody>
          {order.items.map((item) => (
            <tr key={`${item.productId}-${item.productName}`}>
              <td data-label="Məhsul">{item.productName}</td>
              <td data-label="Say">{item.quantity}</td>
              <td data-label="Qiymət">{money(item.unitPrice)}</td>
              <td data-label="Məbləğ">{money(item.unitPrice * item.quantity)}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <div className="receipt-sum">
        <div className="sum-row"><span>Ara cəm</span><b>{money(order.subtotal)}</b></div>
        <div className="sum-row"><span>Endirim</span><b>{order.discount ? `− ${money(order.discount)}` : "—"}</b></div>
        {order.couponCode && <div className="sum-row"><span>Kupon</span><b>{order.couponCode}</b></div>}
        <div className="sum-row"><span>Çatdırılma</span><b>{order.shipping === 0 ? "Pulsuz" : money(order.shipping)}</b></div>
        <div className="total"><span>Ödənilən məbləğ</span><b>{money(order.total)}</b></div>
      </div>

      <p className="receipt-note">Bu çek uğurlu kart ödənişindən sonra verilir. SmartMix · Bakı</p>
    </article>
  );
}
