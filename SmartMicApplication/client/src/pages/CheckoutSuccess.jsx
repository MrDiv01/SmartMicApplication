import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { api } from "../api";
import { Empty } from "../components/Bits";
import Receipt from "../components/Receipt";

export default function CheckoutSuccess() {
  const [params] = useSearchParams();
  const [order, setOrder] = useState(null);
  const [error, setError] = useState("");

  useEffect(() => {
    const sessionId = params.get("session_id");
    if (!sessionId) {
      setError("Ödəniş sessiyası tapılmadı");
      return;
    }
    api("/payments/confirm", { method: "POST", body: { sessionId } })
      .then(setOrder)
      .catch((err) => setError(err.message));
  }, [params]);

  if (error) {
    return (
      <div className="container page">
        <Empty title="Ödəniş təsdiqlənmədi" text={error}>
          <Link className="btn btn-primary" to="/account/orders">Sifarişlərim</Link>
        </Empty>
      </div>
    );
  }

  if (!order) {
    return (
      <div className="container page">
        <p className="muted">Ödəniş yoxlanılır...</p>
      </div>
    );
  }

  if (order.paymentStatus !== "paid") {
    return (
      <div className="container page">
        <Empty title="Ödəniş tamamlanmayıb" text="Çek yalnız uğurlu ödənişdən sonra verilir.">
          <Link className="btn btn-primary" to={`/account/orders/${order.id}`}>Sifarişə bax</Link>
        </Empty>
      </div>
    );
  }

  return (
    <div className="container page receipt-page">
      <Receipt order={order} />
      <div className="receipt-actions">
        <button className="btn btn-primary" type="button" onClick={() => window.print()}>Çeki çap et</button>
        <Link className="btn btn-ghost" to={`/account/orders/${order.id}`}>Sifarişə bax</Link>
      </div>
    </div>
  );
}
