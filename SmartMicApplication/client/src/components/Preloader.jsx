export default function Preloader({ leaving }) {
  return (
    <div className={`preloader ${leaving ? "leave" : ""}`} role="status" aria-label="Yüklənir">
      <div className="preloader-mark">
        <img src="/logo.png" alt="SmartMix" />
        <div className="preloader-bar"><span /></div>
      </div>
    </div>
  );
}
