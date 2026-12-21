export default function Icon({ name, size = 20 }) {
  const props = {
    width: size,
    height: size,
    viewBox: "0 0 24 24",
    fill: "none",
    stroke: "currentColor",
    strokeWidth: "1.7",
    strokeLinecap: "round",
    strokeLinejoin: "round",
    "aria-hidden": "true",
  };
  switch (name) {
    case "search":
      return (<svg {...props}><circle cx="11" cy="11" r="6.5" /><path d="M16.5 16.5 21 21" /></svg>);
    case "bag":
      return (<svg {...props}><path d="M6 8h12l-1 12H7L6 8Z" /><path d="M9 8V7a3 3 0 0 1 6 0v1" /></svg>);
    case "heart":
      return (<svg {...props}><path d="M12 20s-7-4.4-7-9a4 4 0 0 1 7-2 4 4 0 0 1 7 2c0 4.6-7 9-7 9Z" /></svg>);
    case "user":
      return (<svg {...props}><circle cx="12" cy="8" r="3.2" /><path d="M5 19.2c1.4-2.6 3.8-3.9 7-3.9s5.6 1.3 7 3.9" /></svg>);
    case "close":
      return (<svg {...props}><path d="M6 6l12 12M18 6 6 18" /></svg>);
    case "menu":
      return (<svg {...props}><path d="M4 7h16M4 12h16M4 17h12" /></svg>);
    case "plus":
      return (<svg {...props}><path d="M12 5v14M5 12h14" /></svg>);
    case "truck":
      return (<svg {...props}><path d="M3 7h11v8H3zM14 10h4l3 3v2h-7" /><circle cx="7" cy="17.5" r="1.5" /><circle cx="17" cy="17.5" r="1.5" /></svg>);
    case "shield":
      return (<svg {...props}><path d="M12 3 5 6v6c0 4.2 2.8 6.8 7 8 4.2-1.2 7-3.8 7-8V6l-7-3Z" /></svg>);
    case "refresh":
      return (<svg {...props}><path d="M20 12a8 8 0 1 1-2.2-5.5" /><path d="M20 4v5h-5" /></svg>);
    case "chat":
      return (<svg {...props}><path d="M5 16.5 3.5 20 8 18.2A8.5 8.5 0 1 0 5 16.5Z" /></svg>);
    case "phone":
      return (<svg {...props}><rect x="8" y="3" width="8" height="18" rx="2" /><path d="M11 18h2" /></svg>);
    case "laptop":
      return (<svg {...props}><rect x="4" y="5" width="16" height="10" rx="1.5" /><path d="M3 18h18" /></svg>);
    case "audio":
      return (<svg {...props}><path d="M4 13a8 8 0 0 1 16 0" /><path d="M4 13v4a2 2 0 0 0 2 2h1v-6H6a2 2 0 0 0-2 2ZM20 13v4a2 2 0 0 1-2 2h-1v-6h1a2 2 0 0 1 2 2Z" /></svg>);
    case "watch":
      return (<svg {...props}><rect x="8" y="6" width="8" height="12" rx="3" /><path d="M9 6 10 3h4l1 3M9 18l1 3h4l1-3" /></svg>);
    case "tv":
      return (<svg {...props}><rect x="3" y="6" width="18" height="12" rx="2" /><path d="M8 21h8" /></svg>);
    case "tablet":
      return (<svg {...props}><rect x="6" y="3" width="12" height="18" rx="2" /><path d="M11 18h2" /></svg>);
    case "camera":
      return (<svg {...props}><path d="M8 7 9.5 5h5L16 7h3a1 1 0 0 1 1 1v9a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1h3Z" /><circle cx="12" cy="12" r="3" /></svg>);
    case "accessory":
      return (<svg {...props}><path d="M8 8h8v8H8z" /><path d="M12 3v5M12 16v5M3 12h5M16 12h5" /></svg>);
    case "grid":
      return (<svg {...props}><rect x="4" y="4" width="6" height="6" rx="1" /><rect x="14" y="4" width="6" height="6" rx="1" /><rect x="4" y="14" width="6" height="6" rx="1" /><rect x="14" y="14" width="6" height="6" rx="1" /></svg>);
    case "box":
      return (<svg {...props}><path d="M3 8 12 4l9 4-9 4-9-4Z" /><path d="M3 8v8l9 4 9-4V8" /><path d="M12 12v8" /></svg>);
    case "image":
      return (<svg {...props}><rect x="4" y="5" width="16" height="14" rx="2" /><circle cx="9" cy="10" r="1.4" /><path d="m7 16 3.2-3.2a1 1 0 0 1 1.4 0L16 17" /></svg>);
    case "megaphone":
      return (<svg {...props}><path d="M4 10v4l12 4V6L4 10Z" /><path d="M7 14.5V18a2 2 0 0 0 2 2h.5" /></svg>);
    case "ticket":
      return (<svg {...props}><path d="M4 8a2 2 0 0 1 2-2h12a2 2 0 0 1 2 2v2a2 2 0 0 0 0 4v2a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2v-2a2 2 0 0 0 0-4V8Z" /><path d="M12 7v10" /></svg>);
    case "users":
      return (<svg {...props}><circle cx="9" cy="9" r="3" /><path d="M3.5 19c.8-2.4 2.8-3.6 5.5-3.6s4.7 1.2 5.5 3.6" /><circle cx="17" cy="9.5" r="2.2" /><path d="M16.2 15.5c1.6.2 2.9 1 3.8 2.6" /></svg>);
    default:
      return null;
  }
}
