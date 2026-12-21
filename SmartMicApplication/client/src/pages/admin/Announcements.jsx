import { useEffect, useState } from "react";
import { api } from "../../api";
import { Modal } from "../../components/Bits";
import { ask, fail, ok } from "../../ui";

export default function AdminAnnouncements() {
  const [items, setItems] = useState([]);
  const [form, setForm] = useState(null);

  function load() {
    api("/admin/announcements").then(setItems).catch((error) => fail(error.message));
  }
  useEffect(() => { load(); }, []);

  async function save(event) {
    event.preventDefault();
    try {
      if (form.id) await api(`/admin/announcements/${form.id}`, { method: "PUT", body: form });
      else await api("/admin/announcements", { method: "POST", body: form });
      setForm(null);
      ok("Elan saxlanıldı");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  async function remove(item) {
    if (!await ask("Elan", "Silinsin?", "Sil")) return;
    try {
      await api(`/admin/announcements/${item.id}`, { method: "DELETE" });
      ok("Silindi");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head">
        <h1>Elanlar</h1>
        <button type="button" className="btn btn-primary" onClick={() => setForm({ message: "", tone: "promo", isActive: true })}>Yeni elan</button>
      </div>
      <div className="stack-form">
        {items.map((item) => (
          <article key={item.id} className="panel row-between">
            <div>
              <b>{item.message}</b>
              <p className="muted">{item.tone} · {item.isActive ? "aktiv" : "gizli"}</p>
            </div>
            <div className="row-gap">
              <button type="button" className="text-link" onClick={() => setForm(item)}>Düzəlt</button>
              <button type="button" className="text-link danger" onClick={() => remove(item)}>Sil</button>
            </div>
          </article>
        ))}
      </div>
      <Modal open={!!form} title="Elan" onClose={() => setForm(null)}>
        {form && (
          <form className="stack-form" onSubmit={save}>
            <label className="field"><span>Mətn</span><textarea rows={3} value={form.message} onChange={(e) => setForm({ ...form, message: e.target.value })} required /></label>
            <label className="field">
              <span>Ton</span>
              <select value={form.tone} onChange={(e) => setForm({ ...form, tone: e.target.value })}>
                <option value="info">Məlumat</option>
                <option value="promo">Kampaniya</option>
                <option value="warn">Xəbərdarlıq</option>
              </select>
            </label>
            <label className="check"><input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Aktiv</label>
            <button className="btn btn-primary" type="submit">Saxla</button>
          </form>
        )}
      </Modal>
    </div>
  );
}
