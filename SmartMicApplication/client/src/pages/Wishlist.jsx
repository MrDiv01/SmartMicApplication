import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api";
import { Empty } from "../components/Bits";
import ProductCard from "../components/ProductCard";
import { useWish } from "../context/WishContext";

export default function Wishlist() {
  const wish = useWish();
  const [items, setItems] = useState(null);

  useEffect(() => {
    api("/wishlist").then(setItems).catch(() => setItems([]));
  }, [wish.ids]);

  if (!items) return <div className="container page"><div className="skel" /></div>;
  if (items.length === 0) {
    return (
      <div className="container page">
        <Empty title="İstək siyahısı boşdur" text="Ürəyə toxunun, bəyəndikləriniz burada qalsın.">
          <Link className="btn btn-primary" to="/shop">Mağaza</Link>
        </Empty>
      </div>
    );
  }

  return (
    <div className="container page">
      <div className="section-head"><h1>İstək siyahısı</h1></div>
      <div className="grid-products">
        {items.map((product) => (
          <ProductCard key={product.id} product={product} wished onWish={wish.toggle} />
        ))}
      </div>
    </div>
  );
}
