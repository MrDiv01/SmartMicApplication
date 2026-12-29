import { useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { api } from "../api";
import ProductCard from "../components/ProductCard";
import { Empty, Modal } from "../components/Bits";
import { useWish } from "../context/WishContext";

export default function Shop() {
  const [params, setParams] = useSearchParams();
  const wish = useWish();
  const [categories, setCategories] = useState([]);
  const [brands, setBrands] = useState([]);
  const [data, setData] = useState(null);
  const [error, setError] = useState("");
  const [filtersOpen, setFiltersOpen] = useState(false);

  const category = params.get("category") || "";
  const brand = params.get("brand") || "";
  const q = params.get("q") || "";
  const sort = params.get("sort") || "";
  const sale = params.get("sale") === "1";
  const featured = params.get("featured") === "1";
  const page = Number(params.get("page") || 1);

  useEffect(() => {
    api("/categories").then(setCategories).catch(() => {});
    api("/brands").then(setBrands).catch(() => {});
  }, []);

  useEffect(() => {
    const query = new URLSearchParams();
    if (q) query.set("q", q);
    if (category) query.set("category", category);
    if (brand) query.set("brand", brand);
    if (sort) query.set("sort", sort);
    if (sale) query.set("sale", "true");
    if (featured) query.set("featured", "true");
    query.set("page", String(page));
    query.set("pageSize", "12");
    setError("");
    api(`/products?${query.toString()}`)
      .then(setData)
      .catch((err) => setError(err.message));
  }, [q, category, brand, sort, sale, featured, page]);

  function update(next) {
    const merged = {
      q, category, brand, sort,
      sale: sale ? "1" : "",
      featured: featured ? "1" : "",
      page: "1",
      ...next,
    };
    const cleaned = new URLSearchParams();
    Object.entries(merged).forEach(([key, value]) => {
      if (value) cleaned.set(key, value);
    });
    setParams(cleaned);
  }

  const title = sale ? "Endirimlər" : featured ? "Seçilmişlər" : q ? `“${q}”` : "Mağaza";

  return (
    <div className="container page shop-layout">
      <aside className="filters desktop-only">
        <Filters
          categories={categories}
          brands={brands}
          category={category}
          brand={brand}
          sale={sale}
          update={update}
        />
      </aside>
      <div>
        <div className="section-head shop-toolbar">
          <div>
            <p className="kicker">{data ? `${data.total} məhsul` : "Kataloq"}</p>
            <h1>{title}</h1>
          </div>
          <div className="row-gap shop-tools">
            <button type="button" className="btn btn-ghost mobile-only" onClick={() => setFiltersOpen(true)}>Filtrlər</button>
            <select value={sort} onChange={(event) => update({ sort: event.target.value })} aria-label="Sıralama">
              <option value="">Seçilmiş</option>
              <option value="newest">Ən yeni</option>
              <option value="price_asc">Qiymət: artan</option>
              <option value="price_desc">Qiymət: azalan</option>
              <option value="rating">Reytinq</option>
            </select>
          </div>
        </div>
        {error && <Empty title="Siyahı yüklənmədi" text={error} />}
        {!error && !data && <div className="grid-products">{Array.from({ length: 8 }).map((_, i) => <div className="skel" key={i} />)}</div>}
        {data && data.items.length === 0 && <Empty title="Bu filtrdə məhsul yoxdur" text="Filtri təmizləyib yenidən baxın." />}
        {data && data.items.length > 0 && (
          <>
            <div className="grid-products">
              {data.items.map((product) => (
                <ProductCard key={product.id} product={product} wished={wish.has(product.id)} onWish={wish.toggle} />
              ))}
            </div>
            <div className="pager">
              <button type="button" className="btn btn-ghost" disabled={page <= 1} onClick={() => update({ page: String(page - 1) })}>Əvvəlki</button>
              <span>{page} / {Math.max(1, Math.ceil(data.total / data.pageSize))}</span>
              <button type="button" className="btn btn-ghost" disabled={page * data.pageSize >= data.total} onClick={() => update({ page: String(page + 1) })}>Növbəti</button>
            </div>
          </>
        )}
      </div>
      <Modal open={filtersOpen} title="Filtrlər" onClose={() => setFiltersOpen(false)}>
        <Filters categories={categories} brands={brands} category={category} brand={brand} sale={sale} update={(next) => { update(next); setFiltersOpen(false); }} />
      </Modal>
    </div>
  );
}

function Filters({ categories, brands, category, brand, sale, update }) {
  return (
    <>
      <h3>Kateqoriya</h3>
      <div className="stack">
        <button type="button" className={!category ? "on" : ""} onClick={() => update({ category: "" })}>Hamısı</button>
        {categories.map((item) => (
          <button type="button" key={item.id} className={category === item.slug ? "on" : ""} onClick={() => update({ category: item.slug })}>
            {item.name}
          </button>
        ))}
      </div>
      <h3>Brend</h3>
      <div className="stack">
        <button type="button" className={!brand ? "on" : ""} onClick={() => update({ brand: "" })}>Hamısı</button>
        {brands.map((item) => (
          <button type="button" key={item.id} className={brand === item.slug ? "on" : ""} onClick={() => update({ brand: item.slug })}>
            {item.name}
          </button>
        ))}
      </div>
      <label className="check">
        <input type="checkbox" checked={sale} onChange={(event) => update({ sale: event.target.checked ? "1" : "" })} />
        Yalnız endirimdə olanlar
      </label>
    </>
  );
}
