import { useEffect, useState } from "react";
import { api } from "../../api";
import { Modal } from "../../components/Bits";
import { ask, fail, ok } from "../../ui";

const empty = { code: "", description: "", type: "percent", value: 10, minOrder: 0, usageLimit: "", isActive: true, expiresAt: "" };

export default function AdminCoupons() {
  const [items, setItems] = useState([]);
  const [form, setForm] = useState(null);

  function load() {
    api("/admin/coupons").then(setItems).catch((error) => fail(error.message));
  }
  useEffect(() => { load(); }, []);

  async function save(event) {
    event.preventDefault();
    const body = {
      ...form,
      value: Number(form.value),
      minOrder: Number(form.minOrder || 0),
      usageLimit: form.usageLimit === "" ? null : Number(form.usageLimit),
      expiresAt: form.expiresAt ? new Date(form.expiresAt).toISOString() : null,
    };
    try {
      if (form.id) await api(`/admin/coupons/${form.id}`, { method: "PUT", body });
      else await api("/admin/coupons", { method: "POST", body });
      setForm(null);
      ok("Kupon saxlanıldı");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  async function remove(item) {
    if (!await ask(item.code, "Kupon silinsin?", "Sil")) return;
    try {
      await api(`/admin/coupons/${item.id}`, { method: "DELETE" });
      ok("Silindi");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head">
        <h1>Kuponlar</h1>
        <button type="button" className="btn btn-primary" onClick={() => setForm({ ...empty })}>Yeni kupon</button>
      </div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Kod</th><th>Tip</th><th>Dəyər</th><th>Minimum</th><th>İstifadə</th><th>Status</th><th></th></tr></thead>
          <tbody>
            {items.map((item) => (
              <tr key={item.id}>
                <td>{item.code}<div className="muted">{item.description}</div></td>
                <td>{item.type === "percent" ? "Faiz" : "Məbləğ"}</td>
                <td>{item.type === "percent" ? `${item.value}%` : `${item.value} ₼`}</td>
                <td>{item.minOrder} ₼</td>
                <td>{item.usedCount}{item.usageLimit ? ` / ${item.usageLimit}` : ""}</td>
                <td>{item.isActive ? "Aktiv" : "Passiv"}</td>
                <td className="row-gap">
                  <button type="button" className="text-link" onClick={() => setForm({ ...item, usageLimit: item.usageLimit ?? "", expiresAt: item.expiresAt ? item.expiresAt.slice(0, 10) : "" })}>Düzəlt</button>
                  <button type="button" className="text-link danger" onClick={() => remove(item)}>Sil</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Modal open={!!form} title="Kupon" onClose={() => setForm(null)}>
        {form && (
          <form className="stack-form" onSubmit={save}>
            <label className="field"><span>Kod</span><input value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value.toUpperCase() })} required /></label>
            <label className="field"><span>Açıqlama</span><input value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} /></label>
            <div className="form-grid">
              <label className="field">
                <span>Tip</span>
                <select value={form.type} onChange={(e) => setForm({ ...form, type: e.target.value })}>
                  <option value="percent">Faiz</option>
                  <option value="fixed">Sabit məbləğ</option>
                </select>
              </label>
              <label className="field"><span>Dəyər</span><input type="number" min="1" step="0.01" value={form.value} onChange={(e) => setForm({ ...form, value: e.target.value })} /></label>
              <label className="field"><span>Minimum sifariş</span><input type="number" min="0" value={form.minOrder} onChange={(e) => setForm({ ...form, minOrder: e.target.value })} /></label>
              <label className="field"><span>Limit</span><input type="number" min="0" value={form.usageLimit} onChange={(e) => setForm({ ...form, usageLimit: e.target.value })} /></label>
            </div>
            <label className="field"><span>Bitmə tarixi</span><input type="date" value={form.expiresAt || ""} onChange={(e) => setForm({ ...form, expiresAt: e.target.value })} /></label>
            <label className="check"><input type="checkbox" checked={form.isActive} onChange={(e) => setForm({ ...form, isActive: e.target.checked })} /> Aktiv</label>
            <button className="btn btn-primary" type="submit">Saxla</button>
          </form>
        )}
      </Modal>
    </div>
  );
}
