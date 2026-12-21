import { useEffect, useState } from "react";
import { api } from "../../api";
import { Modal } from "../../components/Bits";
import { ask, fail, ok } from "../../ui";

const empty = { title: "", subtitle: "", cta: "Kəşf et", imageUrl: "", linkUrl: "/shop", sortOrder: 1, isActive: true };

export default function AdminBanners() {
  const [items, setItems] = useState([]);
  const [form, setForm] = useState(null);

  function load() {
    api("/admin/banners").then(setItems).catch((error) => fail(error.message));
  }
  useEffect(() => { load(); }, []);

  async function save(event) {
    event.preventDefault();
    const body = { ...form, sortOrder: Number(form.sortOrder || 0) };
    try {
      if (form.id) await api(`/admin/banners/${form.id}`, { method: "PUT", body });
      else await api("/admin/banners", { method: "POST", body });
      setForm(null);
      ok("Banner saxlanıldı");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  async function remove(item) {
    if (!await ask(item.title.replaceAll("\n", " "), "Banner silinsin?", "Sil")) return;
    try {
      await api(`/admin/banners/${item.id}`, { method: "DELETE" });
      ok("Silindi");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head">
        <h1>Bannerlər</h1>
        <button type="button" className="btn btn-primary" onClick={() => setForm({ ...empty })}>Yeni banner</button>
      </div>
      <div className="banner-grid">
        {items.map((item) => (
          <article key={item.id} className="banner-card">
            {item.imageUrl && <img src={item.imageUrl} alt="" />}
            <div>
              <b>{item.title}</b>
              <p className="muted">{item.isActive ? "Aktiv" : "Gizli"} · sıra {item.sortOrder}</p>
              <div className="row-gap">
                <button type="button" className="text-link" onClick={() => setForm(item)}>Düzəlt</button>
                <button type="button" className="text-link danger" onClick={() => remove(item)}>Sil</button>
              </div>
            </div>
          </article>
        ))}
      </div>
      <Modal open={!!form} title="Banner" onClose={() => setForm(null)} wide>
        {form && (
          <form className="stack-form" onSubmit={save}>
            <label className="field"><span>Başlıq (sətir üçün Enter)</span><textarea rows={3} value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} required /></label>
            <label className="field"><span>Alt mətn</span><textarea rows={3} value={form.subtitle} onChange={(e) => setForm({ ...form, subtitle: e.target.value })} /></label>
            <div className="form-grid">
              <label className="field"><span>Düymə</span><input value={form.cta} onChange={(e) => setForm({ ...form, cta: e.target.value })} /></label>
              <label className="field"><span>Keçid</span><input value={form.linkUrl} onChange={(e) => setForm({ ...form, linkUrl: e.target.value })} /></label>
              <label className="field"><span>Sıra</span><input type="number" value={form.sortOrder} onChange={(e) => setForm({ ...form, sortOrder: e.target.value })} /></label>
            </div>
            <label className="field"><span>Şəkil URL</span><input value={form.imageUrl} onChange={(e) => setForm({ ...form, imageUrl: e.target.value })} /></label>
            <label className="check"><input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Aktiv</label>
            <button className="btn btn-primary" type="submit">Saxla</button>
          </form>
        )}
      </Modal>
    </div>
  );
}
