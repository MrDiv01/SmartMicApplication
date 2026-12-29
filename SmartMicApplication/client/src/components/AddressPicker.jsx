import { useEffect, useRef, useState } from "react";
import L from "leaflet";
import "leaflet/dist/leaflet.css";
import { api } from "../api";

const BAKU = { lat: 40.4093, lon: 49.8671 };

const pinIcon = L.divIcon({
  className: "map-pin",
  html: "<span></span>",
  iconSize: [22, 28],
  iconAnchor: [11, 28],
});

function shortAddress(label) {
  return (label || "")
    .replace(/, Azərbaycan$/i, "")
    .replace(/, Azerbaijan$/i, "")
    .trim();
}

export default function AddressPicker({ city, value, onAddress, onCity }) {
  const [hits, setHits] = useState([]);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [hint, setHint] = useState("Ünvan yazın və ya xəritədə pin qoyun.");
  const boxRef = useRef(null);
  const mapEl = useRef(null);
  const mapRef = useRef(null);
  const markerRef = useRef(null);
  const skipSearch = useRef(false);
  const searchSeq = useRef(0);
  const pickRef = useRef(null);

  function placeMarker(lat, lon, zoom = 16) {
    const map = mapRef.current;
    if (!map) return;
    if (markerRef.current) markerRef.current.setLatLng([lat, lon]);
    else markerRef.current = L.marker([lat, lon], { icon: pinIcon, draggable: true }).addTo(map);
    markerRef.current.off("dragend");
    markerRef.current.on("dragend", () => {
      const point = markerRef.current.getLatLng();
      pickRef.current?.(point.lat, point.lng);
    });
    map.flyTo([lat, lon], zoom, { duration: 0.45 });
  }

  async function applyPlace(place) {
    skipSearch.current = true;
    searchSeq.current += 1;
    onAddress(shortAddress(place.address || place.label));
    if (place.city && !/rayon/i.test(place.city)) onCity?.(place.city);
    setHits([]);
    setOpen(false);
    setHint("Ünvan seçildi. Pin-i sürüşdürərək dəqiqləşdirə bilərsiniz.");
    placeMarker(place.lat, place.lon);
  }

  pickRef.current = async (lat, lon) => {
    setBusy(true);
    try {
      const place = await api(`/geo/reverse?lat=${lat}&lon=${lon}`);
      await applyPlace(place);
    } catch (error) {
      setHint(error.message || "Bu nöqtə üçün ünvan tapılmadı.");
      placeMarker(lat, lon);
    } finally {
      setBusy(false);
    }
  };

  useEffect(() => {
    if (!mapEl.current || mapRef.current) return undefined;
    const map = L.map(mapEl.current, { zoomControl: true, attributionControl: true }).setView([BAKU.lat, BAKU.lon], 12);
    L.tileLayer("https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png", {
      attribution: "&copy; OpenStreetMap",
      maxZoom: 19,
    }).addTo(map);
    map.on("click", (event) => pickRef.current?.(event.latlng.lat, event.latlng.lng));
    mapRef.current = map;
    const timer = setTimeout(() => map.invalidateSize(), 120);
    return () => {
      clearTimeout(timer);
      map.remove();
      mapRef.current = null;
      markerRef.current = null;
    };
  }, []);

  useEffect(() => {
    function close(event) {
      if (!boxRef.current?.contains(event.target)) setOpen(false);
    }
    document.addEventListener("mousedown", close);
    return () => document.removeEventListener("mousedown", close);
  }, []);

  useEffect(() => {
    if (skipSearch.current) {
      skipSearch.current = false;
      return undefined;
    }
    const query = value.trim();
    if (query.length < 3) {
      setHits([]);
      setOpen(false);
      return undefined;
    }
    const timer = setTimeout(async () => {
      const seq = ++searchSeq.current;
      setBusy(true);
      try {
        const list = await api(`/geo/search?q=${encodeURIComponent(query)}&city=${encodeURIComponent(city || "")}`);
        if (seq !== searchSeq.current) return;
        const unique = [];
        const seen = new Set();
        for (const hit of list) {
          const key = hit.label;
          if (seen.has(key)) continue;
          seen.add(key);
          unique.push(hit);
        }
        setHits(unique);
        setOpen(true);
        setHint(list.length ? "Siyahıdan ünvan seçin və ya xəritədə pin qoyun." : "Uyğun ünvan tapılmadı. Xəritədən seçə bilərsiniz.");
      } catch (error) {
        if (seq !== searchSeq.current) return;
        setHits([]);
        setHint(error.message || "Ünvan axtarışı alınmadı.");
      } finally {
        if (seq === searchSeq.current) setBusy(false);
      }
    }, 450);
    return () => clearTimeout(timer);
  }, [value]);

  return (
    <div className="address-picker" ref={boxRef}>
      <label className="field">
        <span>Ünvan</span>
        <input
          value={value}
          onChange={(e) => onAddress(e.target.value)}
          onFocus={() => hits.length && setOpen(true)}
          placeholder="Küçə, bina və ya məkan adı"
          autoComplete="off"
          required
        />
      </label>
      {open && hits.length > 0 && (
        <ul className="address-suggest" role="listbox">
          {hits.map((hit) => (
            <li key={`${hit.lat}-${hit.lon}-${hit.label}`}>
              <button type="button" onClick={() => applyPlace(hit)}>
                <b>{shortAddress(hit.label)}</b>
                {hit.city && <small>{hit.city}</small>}
              </button>
            </li>
          ))}
        </ul>
      )}
      <div className="address-map-wrap">
        <div ref={mapEl} className="address-map" />
        <p className="muted">{busy ? "Ünvan axtarılır..." : hint}</p>
      </div>
    </div>
  );
}
