import { useEffect, useState } from "react";
import { Link, Outlet, useLocation, useNavigate } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../context/AuthContext";
import { useCart } from "../context/CartContext";
import { money } from "../format";
import Icon from "./Icons";

export default function StoreLayout() {
  const { user, logout } = useAuth();
  const cart = useCart();
  const navigate = useNavigate();
  const location = useLocation();
  const [menu, setMenu] = useState(false);
  const [accountOpen, setAccountOpen] = useState(false);
  const [searchOpen, setSearchOpen] = useState(false);
  const [q, setQ] = useState("");
  const [hits, setHits] = useState([]);
  const [announce, setAnnounce] = useState([]);

  useEffect(() => {
    api("/announcements").then(setAnnounce).catch(() => setAnnounce([]));
  }, []);

  useEffect(() => {
    document.body.classList.toggle("lock", menu || searchOpen);
    return () => document.body.classList.remove("lock");
  }, [menu, searchOpen]);

  useEffect(() => {
    setAccountOpen(false);
  }, [location.pathname]);

  useEffect(() => {
    if (!searchOpen) return undefined;
    const handle = setTimeout(() => {
      const term = q.trim();
      if (!term) {
        setHits([]);
        return;
      }
      api(`/products?q=${encodeURIComponent(term)}&pageSize=6`)
        .then((data) => setHits(data.items || []))
        .catch(() => setHits([]));
    }, 220);
    return () => clearTimeout(handle);
  }, [q, searchOpen]);

  const ticker = announce.length
    ? announce.map((item) => item.message).join("     ·     ")
    : "SmartMix  ·  elektronika, sakit seçilmiş";

  function closeSearchAndGo(path) {
    setSearchOpen(false);
    navigate(path);
  }

  return (
    <div className="store">
      <div className="ticker" aria-hidden="true">
        <div className="ticker-track">
          <span>{ticker}</span>
          <span>{ticker}</span>
        </div>
      </div>
      <header className="header">
        <div className="header-inner">
          <button type="button" className="icon-btn mobile-only" onClick={() => setMenu(true)} aria-label="Menyu">
            <Icon name="menu" />
          </button>
          <Link to="/" className="brand" aria-label="SmartMix ana səhifə">
            <img src="/logo.png" alt="SmartMix" />
          </Link>
          <nav className="nav">
            <Link to="/shop" className={location.pathname === "/shop" && !location.search ? "active" : ""}>Mağaza</Link>
            <Link to="/shop?sale=1" className={location.search.includes("sale=1") ? "active" : ""}>Endirimlər</Link>
            <Link to="/shop?sort=newest" className={location.search.includes("sort=newest") ? "active" : ""}>Yenilər</Link>
          </nav>
          <div className="header-tools">
            <button type="button" className="icon-btn" onClick={() => setSearchOpen(true)} aria-label="Axtarış">
              <Icon name="search" />
            </button>
            <Link to="/wishlist" className="icon-btn" aria-label="İstək siyahısı"><Icon name="heart" /></Link>
            <Link to="/cart" className="icon-btn" aria-label="Səbət">
              <Icon name="bag" />
              {cart.count > 0 && <i className="count">{cart.count}</i>}
            </Link>
            {user ? (
              <div
                className={`account-menu ${accountOpen ? "open" : ""}`}
                onMouseEnter={() => setAccountOpen(true)}
                onMouseLeave={() => setAccountOpen(false)}
              >
                <button
                  type="button"
                  className="account-chip"
                  aria-expanded={accountOpen}
                  aria-haspopup="menu"
                  onClick={() => setAccountOpen((open) => !open)}
                >
                  <Icon name="user" size={18} />
                  <span>{user.fullName.split(" ")[0]}</span>
                </button>
                <div className="account-drop-wrap">
                  <div className="account-drop" role="menu">
                    <Link to="/account/orders" role="menuitem" onClick={() => setAccountOpen(false)}>Sifarişlərim</Link>
                    <Link to="/account/profile" role="menuitem" onClick={() => setAccountOpen(false)}>Profil</Link>
                  </div>
                </div>
              </div>
            ) : (
              <Link to="/login" className="btn btn-primary btn-sm">Daxil ol</Link>
            )}
          </div>
        </div>
      </header>

      {menu && (
        <div className="sheet" onMouseDown={() => setMenu(false)}>
          <nav onMouseDown={(event) => event.stopPropagation()}>
            <button type="button" className="icon-btn" onClick={() => setMenu(false)} aria-label="Bağla">×</button>
            <Link to="/shop" onClick={() => setMenu(false)}>Mağaza</Link>
            <Link to="/shop?sale=1" onClick={() => setMenu(false)}>Endirimlər</Link>
            <Link to="/shop?sort=newest" onClick={() => setMenu(false)}>Yenilər</Link>
            <Link to="/wishlist" onClick={() => setMenu(false)}>İstək siyahısı</Link>
            <Link to="/account/orders" onClick={() => setMenu(false)}>Sifarişlərim</Link>
            <Link to="/account/profile" onClick={() => setMenu(false)}>Profil</Link>
            {user?.role === "Admin" && <Link to="/admin" onClick={() => setMenu(false)}>Admin panel</Link>}
            {user && <button type="button" onClick={() => { logout(); setMenu(false); }}>Çıxış</button>}
          </nav>
        </div>
      )}

      {searchOpen && (
        <div className="modal-back" onMouseDown={() => setSearchOpen(false)}>
          <div className="search-modal" onMouseDown={(event) => event.stopPropagation()} role="dialog" aria-label="Axtarış">
            <input
              autoFocus
              placeholder="Məhsul, brend və ya SKU"
              value={q}
              onChange={(event) => setQ(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === "Enter" && q.trim()) closeSearchAndGo(`/shop?q=${encodeURIComponent(q.trim())}`);
                if (event.key === "Escape") setSearchOpen(false);
              }}
            />
            <div className="search-hits">
              {hits.map((product) => (
                <button type="button" key={product.id} onClick={() => closeSearchAndGo(`/product/${product.slug}`)}>
                  <img src={product.imageUrl} alt="" />
                  <span><b>{product.name}</b><small>{product.brand}</small></span>
                  <em>{money(product.price)}</em>
                </button>
              ))}
              {q.trim() && hits.length === 0 && <p className="muted">Heç nə tapılmadı</p>}
            </div>
          </div>
        </div>
      )}

      <main>
        <Outlet />
      </main>

      <footer className="footer">
        <div className="container footer-grid">
          <div>
            <img src="/logo.png" alt="" className="footer-logo" />
            <p>Elektronika, sakit seçilmiş. Smartfon, noutbuk, audio və ekran — bir ünvanda.</p>
          </div>
          <div>
            <h4>Mağaza</h4>
            <Link to="/shop">Kataloq</Link>
            <Link to="/shop?sale=1">Endirimlər</Link>
            <Link to="/cart">Səbət</Link>
          </div>
          <div>
            <h4>Hesab</h4>
            <Link to="/login">Daxil ol</Link>
            <Link to="/register">Qeydiyyat</Link>
            <Link to="/account/orders">Sifarişlərim</Link>
            <Link to="/account/profile">Profil</Link>
          </div>
          <div>
            <h4>Əlaqə</h4>
            <p>Bakı, Nəsimi</p>
            <p>hello@smartmix.az</p>
            <p>+994 50 222 33 44</p>
          </div>
        </div>
        <div className="container footer-bottom">© {new Date().getFullYear()} SmartMix</div>
      </footer>
    </div>
  );
}
