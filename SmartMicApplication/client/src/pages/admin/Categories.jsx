import { useEffect, useState } from "react";
import { api } from "../../api";
import { Modal } from "../../components/Bits";
import { ask, fail, ok } from "../../ui";

const icons = ["phone", "laptop", "audio", "watch", "tv", "tablet", "camera", "accessory", "grid"];

export default function AdminCategories() {
  const [categories, setCategories] = useState([]);
  const [brands, setBrands] = useState([]);
  const [form, setForm] = useState(null);
  const [brandName, setBrandName] = useState("");

  function load() {
    api("/admin/categories").then(setCategories).catch((error) => fail(error.message));
    api("/admin/brands").then(setBrands).catch(() => {});
  }
  useEffect(() => { load(); }, []);

  async function save(event) {
    event.preventDefault();
    const body = { name: form.name, icon: form.icon, sortOrder: Number(form.sortOrder || 0), isActive: form.isActive };
    try {
      if (form.id) await api(`/admin/categories/${form.id}`, { method: "PUT", body });
      else await api("/admin/categories", { method: "POST", body });
      setForm(null);
      ok("Kateqoriya saxlanıldı");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  async function remove(item) {
    if (!await ask(item.name, "Kateqoriya silinsin?", "Sil")) return;
    try {
      await api(`/admin/categories/${item.id}`, { method: "DELETE" });
      ok("Silindi");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  async function addBrand(event) {
    event.preventDefault();
    try {
      await api("/admin/brands", { method: "POST", body: { name: brandName } });
      setBrandName("");
      ok("Brend əlavə olundu");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head">
        <h1>Kateqoriyalar və brendlər</h1>
        <button type="button" className="btn btn-primary" onClick={() => setForm({ name: "", icon: "grid", sortOrder: categories.length + 1, isActive: true })}>Yeni kateqoriya</button>
      </div>
      <div className="admin-split">
        <div className="table-wrap">
          <table>
            <thead><tr><th>Ad</th><th>İkon</th><th>Sıra</th><th>Məhsul</th><th></th></tr></thead>
            <tbody>
              {categories.map((item) => (
                <tr key={item.id}>
                  <td>{item.name}{!item.isActive && <span className="muted"> · gizli</span>}</td>
                  <td>{item.icon}</td>
                  <td>{item.sortOrder}</td>
                  <td>{item.productCount}</td>
                  <td className="row-gap">
                    <button type="button" className="text-link" onClick={() => setForm(item)}>Düzəlt</button>
                    <button type="button" className="text-link danger" onClick={() => remove(item)}>Sil</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <section className="panel">
          <h2>Brendlər</h2>
          <form className="coupon-row" onSubmit={addBrand}>
            <input value={brandName} onChange={(e) => setBrandName(e.target.value)} placeholder="Yeni brend" />
            <button className="btn btn-ghost" type="submit">Əlavə et</button>
          </form>
          <div className="chip-row">
            {brands.map((brand) => <span key={brand.id} className="pill">{brand.name}</span>)}
          </div>
        </section>
      </div>
      <Modal open={!!form} title={form?.id ? "Kateqoriya" : "Yeni kateqoriya"} onClose={() => setForm(null)}>
        {form && (
          <form className="stack-form" onSubmit={save}>
            <label className="field"><span>Ad</span><input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} required /></label>
            <label className="field">
              <span>İkon</span>
              <select value={form.icon} onChange={(e) => setForm({ ...form, icon: e.target.value })}>
                {icons.map((icon) => <option key={icon}>{icon}</option>)}
              </select>
            </label>
            <label className="field"><span>Sıra</span><input type="number" value={form.sortOrder} onChange={(e) => setForm({ ...form, sortOrder: e.target.value })} /></label>
            <label className="check"><input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Aktiv</label>
            <button className="btn btn-primary" type="submit">Saxla</button>
          </form>
        )}
      </Modal>
    </div>
  );
}
