import { useEffect, useState } from "react";
import { api } from "../../api";
import { when } from "../../format";
import { ask, fail, ok } from "../../ui";

export default function AdminUsers() {
  const [users, setUsers] = useState([]);

  function load() {
    api("/admin/users").then(setUsers).catch((error) => fail(error.message));
  }
  useEffect(() => { load(); }, []);

  async function toggle(user) {
    const next = !user.isActive;
    const yes = await ask(user.fullName, next ? "Hesab yenidən aktiv olsun?" : "Hesab dondurulsun?", next ? "Aktiv et" : "Dondur");
    if (!yes) return;
    try {
      await api(`/admin/users/${user.id}/active`, { method: "PATCH", body: { isActive: next } });
      ok(next ? "Hesab aktivdir" : "Hesab donduruldu");
      load();
    } catch (error) {
      fail(error.message);
    }
  }

  return (
    <div className="admin-page">
      <div className="section-head"><h1>İstifadəçilər</h1></div>
      <div className="table-wrap">
        <table>
          <thead><tr><th>Ad</th><th>Email</th><th>Telefon</th><th>Rol</th><th>Tarix</th><th>Status</th></tr></thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.id}>
                <td>{user.fullName}</td>
                <td>{user.email}</td>
                <td>{user.phone || "—"}</td>
                <td>{user.role === "Admin" ? "Admin" : "Müştəri"}</td>
                <td>{when(user.createdAt)}</td>
                <td>
                  <button type="button" className={`pill ${user.isActive ? "Delivered" : "Cancelled"}`} onClick={() => toggle(user)}>
                    {user.isActive ? "Aktiv" : "Dondurulub"}
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
