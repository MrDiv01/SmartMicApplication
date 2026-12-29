export function money(value) {
  const n = Number(value || 0);
  const digits = Number.isInteger(n) ? 0 : 2;
  return `${n.toLocaleString("az-AZ", { minimumFractionDigits: digits, maximumFractionDigits: digits })} ₼`;
}

export function discount(price, compare) {
  if (!compare || Number(compare) <= Number(price)) return 0;
  return Math.round((1 - Number(price) / Number(compare)) * 100);
}

export function shippingOf(items) {
  return (items || []).reduce((sum, line) => sum + Number(line.product?.shippingFee || 0) * Number(line.quantity || 0), 0);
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
  AwaitingPayment: "Ödəniş gözləyir",
  Pending: "Gözləyir",
  Confirmed: "Təsdiqləndi",
  Processing: "Hazırlanır",
  Shipped: "Yoldadır",
  Delivered: "Çatdırıldı",
  Cancelled: "Ləğv edildi",
};

export const STATUS_ORDER = ["AwaitingPayment", "Pending", "Confirmed", "Processing", "Shipped", "Delivered", "Cancelled"];

export function payLabel(order) {
  if (!order) return "";
  if (order.paymentMethod === "cod") return "Qapıda nağd";
  if (order.paymentStatus === "paid") return "Kart · Ödənilib";
  if (order.paymentStatus === "unpaid") return "Kart · Ödəniş gözləyir";
  return "Kart";
}

export function snapshot(product) {
  return {
    id: product.id,
    name: product.name,
    slug: product.slug,
    price: product.price,
    compareAtPrice: product.compareAtPrice,
    shippingFee: product.shippingFee,
    imageUrl: product.imageUrl,
    stock: product.stock,
    brand: product.brand,
    badge: product.badge,
    sku: product.sku,
  };
}
