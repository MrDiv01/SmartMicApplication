import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api";
import ProductCard from "../components/ProductCard";
import Icon from "../components/Icons";
import { Empty } from "../components/Bits";
import { useWish } from "../context/WishContext";

export default function Home() {
  const [data, setData] = useState(null);
  const [error, setError] = useState("");
  const wish = useWish();

  useEffect(() => {
    api("/home").then(setData).catch((err) => setError(err.message));
  }, []);

  if (error) {
    return (
      <div className="container page">
        <Empty title="Mağaza açılmadı" text={error} />
      </div>
    );
  }
  if (!data) return <HomeSkeleton />;

  return (
    <>
      <Hero banners={data.banners} />
      <section className="container cats">
        {data.categories.map((category) => (
          <Link key={category.id} to={`/shop?category=${category.slug}`} className="cat-chip">
            <Icon name={category.icon} size={18} />
            <span>{category.name}</span>
            <small>{category.productCount}</small>
          </Link>
        ))}
      </section>
      <Rail kicker="Bu həftə" title="Endirimdə" to="/shop?sale=1" products={data.onSale} wish={wish} />
      <Rail kicker="SmartMix seçimi" title="Seçilmişlər" to="/shop?featured=1" products={data.featured} wish={wish} />
      <section className="container trust">
        {[
          ["truck", "Çatdırılma", "Hər məhsulun çatdırılma haqqı ayrıca"],
          ["refresh", "14 gün qaytarma", "Açılmamış məhsul geri qaytarılır"],
          ["shield", "Rəsmi zəmanət", "İstehsalçı zəmanəti ilə"],
          ["chat", "Sürətli dəstək", "Sifariş statusu hesabınızda"],
        ].map(([icon, title, text]) => (
          <article key={title} className="trust-item">
            <Icon name={icon} />
            <div>
              <b>{title}</b>
              <p>{text}</p>
            </div>
          </article>
        ))}
      </section>
      <Rail kicker="Kataloq" title="Yenicə gələnlər" to="/shop?sort=newest" products={data.newest} wish={wish} />
    </>
  );
}

function Hero({ banners }) {
  const [index, setIndex] = useState(0);
  useEffect(() => {
    if (banners.length < 2) return undefined;
    const timer = setInterval(() => setIndex((value) => (value + 1) % banners.length), 5600);
    return () => clearInterval(timer);
  }, [banners.length]);

  const banner = banners[index] || {
    title: "Elektronika,\nbir toxunuşda.",
    subtitle: "Smartfon, noutbuk, audio və ekran. Sakit seçim, aydın qiymət.",
    cta: "Mağazaya keç",
    linkUrl: "/shop",
    imageUrl: "",
  };
  const lines = banner.title.split("\n");

  return (
    <section className="container hero">
      <div className="hero-copy">
        <p className="kicker">SmartMix · elektronika</p>
        <h1 className="display">
          {lines.map((line, lineIndex) => (
            <span key={lineIndex} className={lineIndex === 1 ? "blue" : ""}>{line}</span>
          ))}
        </h1>
        <p className="lead">{banner.subtitle}</p>
        <div className="hero-actions">
          <Link className="btn btn-primary" to={safeStorePath(banner.linkUrl)}>{banner.cta || "Kəşf et"}</Link>
          <Link className="btn btn-ghost" to="/shop?sale=1">Endirimlər</Link>
        </div>
        <div className="dots">
          {banners.map((item, dot) => (
            <button key={item.id} type="button" className={dot === index ? "on" : ""} onClick={() => setIndex(dot)} aria-label={`Banner ${dot + 1}`} />
          ))}
        </div>
      </div>
      <div className="hero-visual">
        {banner.imageUrl && <img src={banner.imageUrl} alt="" />}
        <div className="hero-float">
          <span>Bakı</span>
          <b>Çatdırılma</b>
          <small>məhsula görə</small>
        </div>
      </div>
    </section>
  );
}

function Rail({ kicker, title, to, products, wish }) {
  if (!products?.length) return null;
  return (
    <section className="container section">
      <div className="section-head">
        <div>
          <p className="kicker">{kicker}</p>
          <h2>{title}</h2>
        </div>
        <Link to={to}>Hamısına bax</Link>
      </div>
      <div className="grid-products">
        {products.slice(0, 4).map((product) => (
          <ProductCard key={product.id} product={product} wished={wish.has(product.id)} onWish={wish.toggle} />
        ))}
      </div>
    </section>
  );
}

function safeStorePath(value) {
  if (!value || !value.startsWith("/") || value.startsWith("//") || value.includes("\\") || value.includes(":")) return "/shop";
  return value;
}

function HomeSkeleton() {
  return (
    <div className="container page">
      <div className="hero skel-hero" />
      <div className="grid-products">
        {Array.from({ length: 4 }).map((_, index) => <div className="skel" key={index} />)}
      </div>
    </div>
  );
}
