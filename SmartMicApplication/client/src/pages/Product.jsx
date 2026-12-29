import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api";
import ProductCard from "../components/ProductCard";
import { Empty, Price, Qty, Stars } from "../components/Bits";
import { useAuth } from "../context/AuthContext";
import { useCart } from "../context/CartContext";
import { useUi } from "../context/UiContext";
import { useWish } from "../context/WishContext";
import { money } from "../format";
import { fail, ok } from "../ui";

export default function ProductPage() {
  const { slug } = useParams();
  const { user } = useAuth();
  const cart = useCart();
  const ui = useUi();
  const wish = useWish();
  const [product, setProduct] = useState(null);
  const [error, setError] = useState("");
  const [qty, setQty] = useState(1);
  const [rating, setRating] = useState(5);
  const [comment, setComment] = useState("");
  const [sending, setSending] = useState(false);

  useEffect(() => {
    setProduct(null);
    setError("");
    setQty(1);
    api(`/products/${slug}`).then(setProduct).catch((err) => setError(err.message));
  }, [slug]);

  async function add() {
    try {
      await cart.add(product, qty);
      ui.toast("Səbətə əlavə olundu");
    } catch (err) {
      fail(err.message);
    }
  }

  async function review(event) {
    event.preventDefault();
    setSending(true);
    try {
      await api(`/products/${product.id}/reviews`, { method: "POST", body: { rating, comment } });
      const fresh = await api(`/products/${slug}`);
      setProduct(fresh);
      setComment("");
      ok("Rəyiniz qeyd olundu");
    } catch (err) {
      fail(err.message);
    } finally {
      setSending(false);
    }
  }

  if (error) return <div className="container page"><Empty title="Məhsul tapılmadı" text={error} /></div>;
  if (!product) return <div className="container page"><div className="skel skel-pdp" /></div>;

  return (
    <div className="container page">
      <p className="crumbs">
        <Link to="/shop">Mağaza</Link>
        <span>/</span>
        <Link to={`/shop?category=${product.categorySlug}`}>{product.category}</Link>
      </p>
      <div className="pdp">
        <div className="pdp-media">
          {product.badge && <span className="flag">{product.badge}</span>}
          <img src={product.imageUrl} alt={product.name} />
        </div>
        <div className="pdp-info">
          <p className="kicker">{product.brand}</p>
          <h1>{product.name}</h1>
          <div className="rating-line">
            <Stars value={product.rating} />
            <span>{product.reviewCount} rəy</span>
            <span className="muted">SKU {product.sku}</span>
          </div>
          <Price price={product.price} compare={product.compareAtPrice} />
          <p className="lead">{product.shortDescription}</p>
          <p>{product.description}</p>
          <div className="buy-row pdp-buy">
            <Qty value={qty} max={Math.max(1, product.stock)} onChange={(value) => setQty(Math.max(1, value))} />
            <button type="button" className="btn btn-primary" disabled={product.stock < 1} onClick={add}>
              {product.stock < 1 ? "Tükənib" : "Səbətə at"}
            </button>
            <button type="button" className={`btn btn-ghost ${wish.has(product.id) ? "hot" : ""}`} onClick={() => wish.toggle(product)}>
              {wish.has(product.id) ? "Siyahıdadır" : "İstəyə al"}
            </button>
          </div>
          <p className="muted">{product.stock > 0 ? `${product.stock} ədəd stokda` : "Tezliklə yenidən"} · Çatdırılma {Number(product.shippingFee) === 0 ? "pulsuz" : money(product.shippingFee)} · Alış üçün hesab tələb olunur</p>
          {product.specs?.length > 0 && (
            <dl className="spec-list">
              {product.specs.map((spec) => (
                <div key={spec.k}>
                  <dt>{spec.k}</dt>
                  <dd>{spec.v}</dd>
                </div>
              ))}
            </dl>
          )}
        </div>
      </div>

      <section className="section">
        <div className="section-head"><h2>Rəylər</h2></div>
        {user ? (
          <form className="review-form" onSubmit={review}>
            <label className="field">
              <span>Reytinq</span>
              <select value={rating} onChange={(event) => setRating(Number(event.target.value))}>
                {[5, 4, 3, 2, 1].map((n) => <option key={n} value={n}>{n} ulduz</option>)}
              </select>
            </label>
            <label className="field grow">
              <span>Rəyiniz</span>
              <textarea value={comment} onChange={(event) => setComment(event.target.value)} rows={3} placeholder="Məhsul barədə qısa qeyd" />
            </label>
            <button className="btn btn-primary" disabled={sending} type="submit">{sending ? "Göndərilir" : "Rəy yaz"}</button>
          </form>
        ) : (
          <p className="muted">Rəy yazmaq üçün <Link to={`/login?next=/product/${product.slug}`}>daxil olun</Link>.</p>
        )}
        <div className="review-list">
          {product.reviews.length === 0 && <p className="muted">Hələ rəy yoxdur.</p>}
          {product.reviews.map((reviewItem) => (
            <article key={reviewItem.id}>
              <div><b>{reviewItem.userName}</b><Stars value={reviewItem.rating} /></div>
              <p>{reviewItem.comment}</p>
            </article>
          ))}
        </div>
      </section>

      {product.related?.length > 0 && (
        <section className="section">
          <div className="section-head"><h2>Bənzər məhsullar</h2></div>
          <div className="grid-products">
            {product.related.map((item) => (
              <ProductCard key={item.id} product={item} wished={wish.has(item.id)} onWish={wish.toggle} />
            ))}
          </div>
        </section>
      )}
    </div>
  );
}
