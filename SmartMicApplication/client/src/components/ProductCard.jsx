import { Link, useNavigate } from "react-router-dom";
import { Price } from "./Bits";
import Icon from "./Icons";
import { useCart } from "../context/CartContext";
import { useUi } from "../context/UiContext";
import { fail } from "../ui";

export default function ProductCard({ product, wished, onWish }) {
  const cart = useCart();
  const ui = useUi();
  const navigate = useNavigate();
  const off = product.stock < 1;

  async function add(event) {
    event.preventDefault();
    event.stopPropagation();
    try {
      await cart.add(product, 1);
      ui.toast("Səbətə əlavə olundu");
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <article className="card">
      <Link to={`/product/${product.slug}`} className="card-media">
        {product.badge && <span className="flag">{product.badge}</span>}
        {product.stock > 0 && product.stock <= 5 && <span className="flag soft">Son {product.stock}</span>}
        <img src={product.imageUrl} alt={product.name} />
        <button
          type="button"
          className={`icon-btn card-wish mobile-only ${wished ? "hot" : ""}`}
          aria-label="İstək siyahısı"
          onClick={(event) => {
            event.preventDefault();
            event.stopPropagation();
            onWish?.(product);
          }}
        >
          <Icon name="heart" size={16} />
        </button>
      </Link>
      <div className="card-body">
        <p className="brand-line">{product.brand}</p>
        <Link to={`/product/${product.slug}`} className="card-title">{product.name}</Link>
        <div className="card-row">
          <Price price={product.price} compare={product.compareAtPrice} />
          <div className="card-actions">
            <button type="button" className={`icon-btn desktop-wish ${wished ? "hot" : ""}`} aria-label="İstək siyahısı" onClick={() => onWish?.(product)}>
              <Icon name="heart" size={18} />
            </button>
            <button type="button" className="icon-btn fill" disabled={off} aria-label="Səbətə at" onClick={add}>
              <Icon name="plus" size={18} />
            </button>
          </div>
        </div>
        {off && <button type="button" className="text-link" onClick={() => navigate(`/product/${product.slug}`)}>Tükənib</button>}
      </div>
    </article>
  );
}
