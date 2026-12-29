import { useEffect, useState } from "react";
import { api } from "../../api";
import { Modal } from "../../components/Bits";
import { money } from "../../format";
import { ask, fail, ok } from "../../ui";

const empty = {
  name: "", sku: "", shortDescription: "", description: "", price: "", compareAtPrice: "", shippingFee: 0,
  stock: 10, categoryId: "", brandId: "", isFeatured: false, isActive: true, imageUrl: "", badge: "", specs: [],
};

export default function AdminProducts() {
  const [items, setItems] = useState([]);
  const [categories, setCategories] = useState([]);
  const [brands, setBrands] = useState([]);
  const [q, setQ] = useState("");
  const [form, setForm] = useState(null);

  function load(term = q) {
    api(`/admin/products${term ? `?q=${encodeURIComponent(term)}` : ""}`).then(setItems).catch((error) => fail(error.message));
  }

  useEffect(() => {
    load("");
    api("/admin/categories").then(setCategories).catch(() => {});
    api("/admin/brands").then(setBrands).catch(() => {});
  }, []);

  function edit(product) {
    setForm({
      id: product.id,
      name: product.name,
      sku: product.sku,
      shortDescription: product.shortDescription,
      description: product.description,
      price: product.price,
      compareAtPrice: product.compareAtPrice || "",
      shippingFee: product.shippingFee ?? 0,
      stock: product.stock,
      categoryId: product.categoryId,
      brandId: product.brandId,
      isFeatured: product.isFeatured,
      isActive: product.isActive,
      imageUrl: product.imageUrl,
      badge: product.badge,
      specs: product.specs || [],
    });
  }

  function set(key, value) {
    setForm((current) => ({ ...current, [key]: value }));
  }

  async function save(event) {
    event.preventDefault();
    const body = {
      ...form,
      price: Number(form.price),
      compareAtPrice: form.compareAtPrice === "" ? null : Number(form.compareAtPrice),
      shippingFee: Number(form.shippingFee || 0),
      stock: Number(form.stock),
      categoryId: Number(form.categoryId),
      brandId: Number(form.brandId),
      specs: (form.specs || []).filter((spec) => spec.k && spec.v),
    };
    try {
      if (form.id) await api(`/admin/products/${form.id}`, { method: "PUT", body });
      else await api("/admin/products", { method: "POST", body });
      setForm(null);
      ok("Məhsul saxlanıldı");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  async function remove(product) {
    const yes = await ask(product.name, "Məhsul silinsin? Sifarişdə varsa yalnız satışdan çıxarılacaq.", "Sil");
    if (!yes) return;
    try {
      const res = await api(`/admin/products/${product.id}`, { method: "DELETE" });
      ok(res.message);
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head">
        <h1>Məhsullar</h1>
        <div className="row-gap">
          <input value={q} onChange={(e) => setQ(e.target.value)} placeholder="Axtar" onKeyDown={(e) => e.key === "Enter" && load()} />
          <button type="button" className="btn btn-primary" onClick={() => setForm({ ...empty, categoryId: categories[0]?.id || "", brandId: brands[0]?.id || "" })}>Yeni məhsul</button>
        </div>
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th></th><th>Ad</th><th>SKU</th><th>Qiymət</th><th>Çatdırılma</th><th>Stok</th><th>Status</th><th></th></tr></thead>
          <tbody>
            {items.map((product) => (
              <tr key={product.id}>
                <td><img className="thumb" src={product.imageUrl} alt="" /></td>
                <td>{product.name}<div className="muted">{product.brand}</div></td>
                <td>{product.sku}</td>
                <td>{money(product.price)}</td>
                <td>{Number(product.shippingFee) === 0 ? "Pulsuz" : money(product.shippingFee)}</td>
                <td>{product.stock}</td>
                <td>{product.isActive ? "Aktiv" : "Gizli"}{product.isFeatured ? " · Seçilmiş" : ""}</td>
                <td className="row-gap">
                  <button type="button" className="text-link" onClick={() => edit(product)}>Düzəlt</button>
                  <button type="button" className="text-link danger" onClick={() => remove(product)}>Sil</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>

      <Modal open={!!form} title={form?.id ? "Məhsulu düzəlt" : "Yeni məhsul"} onClose={() => setForm(null)} wide>
        {form && (
          <form className="stack-form" onSubmit={save}>
            <div className="form-grid">
              <label className="field"><span>Ad</span><input value={form.name} onChange={(e) => set("name", e.target.value)} required /></label>
              <label className="field"><span>SKU</span><input value={form.sku} onChange={(e) => set("sku", e.target.value)} placeholder="Boşdursa avtomatik" /></label>
              <label className="field">
                <span>Kateqoriya</span>
                <select value={form.categoryId} onChange={(e) => set("categoryId", e.target.value)}>
                  {categories.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
                </select>
              </label>
              <label className="field">
                <span>Brend</span>
                <select value={form.brandId} onChange={(e) => set("brandId", e.target.value)}>
                  {brands.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
                </select>
              </label>
              <label className="field"><span>Qiymət</span><input type="number" min="1" step="0.01" value={form.price} onChange={(e) => set("price", e.target.value)} required /></label>
              <label className="field"><span>Köhnə qiymət</span><input type="number" min="0" step="0.01" value={form.compareAtPrice} onChange={(e) => set("compareAtPrice", e.target.value)} /></label>
              <label className="field"><span>Çatdırılma</span><input type="number" min="0" step="0.01" value={form.shippingFee} onChange={(e) => set("shippingFee", e.target.value)} /></label>
              <label className="field"><span>Stok</span><input type="number" min="0" value={form.stock} onChange={(e) => set("stock", e.target.value)} /></label>
              <label className="field"><span>Nişan</span><input value={form.badge} onChange={(e) => set("badge", e.target.value)} placeholder="Yeni, Hit" /></label>
            </div>
            <label className="field"><span>Şəkil URL</span><input value={form.imageUrl} onChange={(e) => set("imageUrl", e.target.value)} /></label>
            <label className="field"><span>Qısa mətn</span><input value={form.shortDescription} onChange={(e) => set("shortDescription", e.target.value)} /></label>
            <label className="field"><span>Təsvir</span><textarea rows={3} value={form.description} onChange={(e) => set("description", e.target.value)} /></label>
            <div className="spec-edit">
              <div className="section-head"><h3>Xüsusiyyətlər</h3><button type="button" className="text-link" onClick={() => set("specs", [...form.specs, { k: "", v: "" }])}>Əlavə et</button></div>
              {form.specs.map((spec, index) => (
                <div className="form-grid" key={index}>
                  <input placeholder="Ad" value={spec.k} onChange={(e) => {
                    const specs = [...form.specs];
                    specs[index] = { ...spec, k: e.target.value };
                    set("specs", specs);
                  }} />
                  <input placeholder="Dəyər" value={spec.v} onChange={(e) => {
                    const specs = [...form.specs];
                    specs[index] = { ...spec, v: e.target.value };
                    set("specs", specs);
                  }} />
                </div>
              ))}
            </div>
            <label className="check"><input type="checkbox" checked={form.isFeatured} onChange={(e) => set("isFeatured", e.target.checked)} /> Seçilmiş</label>
            <label className="check"><input type="checkbox" checked={form.isActive} onChange={(e) => set("isActive", e.target.checked)} /> Satışda</label>
            <button className="btn btn-primary" type="submit">Saxla</button>
          </form>
        )}
      </Modal>
    </div>
  );
}
