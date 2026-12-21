export async function api(path, { method = "GET", body, token } = {}) {
  const headers = {};
  if (body !== undefined) headers["Content-Type"] = "application/json";
  const stored = token === undefined ? localStorage.getItem("sm_token") : token;
  if (stored) headers.Authorization = `Bearer ${stored}`;

  const res = await fetch(path.startsWith("/api") ? path : `/api${path}`, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  });

  const text = await res.text();
  let data = null;
  if (text) {
    try {
      data = JSON.parse(text);
    } catch {
      data = { message: text };
    }
  }
  if (!res.ok) {
    const error = new Error(data?.message || "Xəta baş verdi");
    error.status = res.status;
    throw error;
  }
  return data;
}
