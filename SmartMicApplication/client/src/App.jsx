import { useEffect, useState } from "react";
import { Navigate, Route, Routes, useLocation } from "react-router-dom";
import Preloader from "./components/Preloader";
import StoreLayout from "./components/StoreLayout";
import AdminLayout from "./components/AdminLayout";
import { AuthProvider, useAuth } from "./context/AuthContext";
import { CartProvider } from "./context/CartContext";
import { UiProvider } from "./context/UiContext";
import { WishProvider } from "./context/WishContext";
import Home from "./pages/Home";
import Shop from "./pages/Shop";
import ProductPage from "./pages/Product";
import CartPage from "./pages/Cart";
import Checkout from "./pages/Checkout";
import CheckoutSuccess from "./pages/CheckoutSuccess";
import Login from "./pages/Login";
import Register from "./pages/Register";
import Profile from "./pages/Profile";
import ProfileEdit from "./pages/ProfileEdit";
import Orders from "./pages/Orders";
import OrderDetail from "./pages/OrderDetail";
import OrderReceipt from "./pages/OrderReceipt";
import Wishlist from "./pages/Wishlist";
import Dashboard from "./pages/admin/Dashboard";
import AdminOrders from "./pages/admin/Orders";
import AdminProducts from "./pages/admin/Products";
import AdminCategories from "./pages/admin/Categories";
import AdminBanners from "./pages/admin/Banners";
import AdminAnnouncements from "./pages/admin/Announcements";
import AdminCoupons from "./pages/admin/Coupons";
import AdminUsers from "./pages/admin/Users";
import { Empty } from "./components/Bits";

function RequireAuth({ children }) {
  const { user, ready } = useAuth();
  const location = useLocation();
  if (!ready) return null;
  if (!user) return <Navigate to={`/login?next=${encodeURIComponent(location.pathname)}`} replace />;
  return children;
}

function RequireAdmin({ children }) {
  const { user, ready } = useAuth();
  const location = useLocation();
  if (!ready) return null;
  if (!user) return <Navigate to={`/login?next=${encodeURIComponent(location.pathname)}`} replace />;
  if (user.role !== "Admin") return <Navigate to="/" replace />;
  return children;
}

function Shell() {
  const { ready } = useAuth();
  const [minDone, setMinDone] = useState(false);
  const [leaving, setLeaving] = useState(false);
  const [show, setShow] = useState(true);

  useEffect(() => {
    const timer = setTimeout(() => setMinDone(true), 1100);
    return () => clearTimeout(timer);
  }, []);

  const booting = !ready || !minDone;
  useEffect(() => {
    if (booting) return undefined;
    setLeaving(true);
    const timer = setTimeout(() => setShow(false), 480);
    return () => clearTimeout(timer);
  }, [booting]);

  return (
    <>
      {show && <Preloader leaving={leaving} />}
      <Routes>
        <Route element={<StoreLayout />}>
          <Route index element={<Home />} />
          <Route path="shop" element={<Shop />} />
          <Route path="product/:slug" element={<ProductPage />} />
          <Route path="cart" element={<CartPage />} />
          <Route path="checkout" element={<RequireAuth><Checkout /></RequireAuth>} />
          <Route path="checkout/success" element={<RequireAuth><CheckoutSuccess /></RequireAuth>} />
          <Route path="login" element={<Login />} />
          <Route path="register" element={<Register />} />
          <Route path="account" element={<RequireAuth><Navigate to="/account/profile" replace /></RequireAuth>} />
          <Route path="account/profile" element={<RequireAuth><Profile /></RequireAuth>} />
          <Route path="account/profile/edit" element={<RequireAuth><ProfileEdit /></RequireAuth>} />
          <Route path="account/orders" element={<RequireAuth><Orders /></RequireAuth>} />
          <Route path="account/orders/:id" element={<RequireAuth><OrderDetail /></RequireAuth>} />
          <Route path="account/orders/:id/receipt" element={<RequireAuth><OrderReceipt /></RequireAuth>} />
          <Route path="wishlist" element={<RequireAuth><Wishlist /></RequireAuth>} />
          <Route path="*" element={<div className="container page"><Empty title="Səhifə tapılmadı" text="Ünvan yanlışdır." /></div>} />
        </Route>
        <Route path="admin" element={<RequireAdmin><AdminLayout /></RequireAdmin>}>
          <Route index element={<Dashboard />} />
          <Route path="orders" element={<AdminOrders />} />
          <Route path="products" element={<AdminProducts />} />
          <Route path="categories" element={<AdminCategories />} />
          <Route path="banners" element={<AdminBanners />} />
          <Route path="announcements" element={<AdminAnnouncements />} />
          <Route path="coupons" element={<AdminCoupons />} />
          <Route path="users" element={<AdminUsers />} />
        </Route>
      </Routes>
    </>
  );
}

export default function App() {
  return (
    <AuthProvider>
      <UiProvider>
        <CartProvider>
          <WishProvider>
            <Shell />
          </WishProvider>
        </CartProvider>
      </UiProvider>
    </AuthProvider>
  );
}
