export const FREE_SHIP = 150;
export const SHIP = 8.9;

export function money(value) {
  const n = Number(value || 0);
  const digits = Number.isInteger(n) ? 0 : 2;
  return `${n.toLocaleString("az-AZ", { minimumFractionDigits: digits, maximumFractionDigits: digits })} ₼`;
}

export function discount(price, compare) {
  if (!compare || Number(compare) <= Number(price)) return 0;
  return Math.round((1 - Number(price) / Number(compare)) * 100);
}

export function shippingOf(subtotal) {
  if (subtotal <= 0 || subtotal >= FREE_SHIP) return 0;
  return SHIP;
}

const months = ["yan", "fev", "mar", "apr", "may", "iyn", "iyl", "avq", "sen", "okt", "noy", "dek"];

export function when(iso) {
  if (!iso) return "";
  const date = new Date(iso);
  const hours = String(date.getHours()).padStart(2, "0");
  const minutes = String(date.getMinutes()).padStart(2, "0");
  return `${date.getDate()} ${months[date.getMonth()]} ${date.getFullYear()}, ${hours}:${minutes}`;
}

export const STATUS = {
  Pending: "Gözləyir",
  Confirmed: "Təsdiqləndi",
  Processing: "Hazırlanır",
  Shipped: "Yoldadır",
  Delivered: "Çatdırıldı",
  Cancelled: "Ləğv edildi",
};

export const STATUS_ORDER = ["Pending", "Confirmed", "Processing", "Shipped", "Delivered", "Cancelled"];

export function snapshot(product) {
  return {
    id: product.id,
    name: product.name,
    slug: product.slug,
    price: product.price,
    compareAtPrice: product.compareAtPrice,
    imageUrl: product.imageUrl,
    stock: product.stock,
    brand: product.brand,
    badge: product.badge,
    sku: product.sku,
  };
}
