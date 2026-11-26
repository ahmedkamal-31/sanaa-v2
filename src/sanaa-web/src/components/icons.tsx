// Inline SVG icon set — no emoji, no external fonts, renders everywhere.
const P = {
  star: 'M12 2l2.9 6.26 6.6.57-5 4.36 1.5 6.46L12 16.9 5.99 19.65l1.5-6.46-5-4.36 6.6-.57z',
  pin: 'M12 2a7 7 0 0 0-7 7c0 5.25 7 13 7 13s7-7.75 7-13a7 7 0 0 0-7-7zm0 9.5A2.5 2.5 0 1 1 12 6.5a2.5 2.5 0 0 1 0 5z',
  bell: 'M12 22a2.5 2.5 0 0 0 2.45-2h-4.9A2.5 2.5 0 0 0 12 22zm7-6v-5a7 7 0 0 0-5-6.71V4a2 2 0 1 0-4 0v.29A7 7 0 0 0 5 11v5l-2 2v1h18v-1l-2-2z',
  chat: 'M20 2H4a2 2 0 0 0-2 2v18l4-4h14a2 2 0 0 0 2-2V4a2 2 0 0 0-2-2z',
  search: 'M15.5 14h-.79l-.28-.27a6.5 6.5 0 1 0-.7.7l.27.28v.79l5 4.99L20.49 19l-4.99-5zm-6 0A4.5 4.5 0 1 1 14 9.5 4.5 4.5 0 0 1 9.5 14z',
  calendar: 'M19 4h-1V2h-2v2H8V2H6v2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V6a2 2 0 0 0-2-2zm0 16H5V10h14zM5 8V6h14v2z',
  phone: 'M6.62 10.79a15.05 15.05 0 0 0 6.59 6.59l2.2-2.2a1 1 0 0 1 1.02-.24 11.4 11.4 0 0 0 3.57.57 1 1 0 0 1 1 1V20a1 1 0 0 1-1 1A17 17 0 0 1 3 4a1 1 0 0 1 1-1h3.5a1 1 0 0 1 1 1 11.4 11.4 0 0 0 .57 3.57 1 1 0 0 1-.25 1.02l-2.2 2.2z',
  wave: 'M7 11.5V7a1.5 1.5 0 0 1 3 0v3.5h.5V5a1.5 1.5 0 0 1 3 0v5.5h.5V6.5a1.5 1.5 0 0 1 3 0V12c0 4.4-3.6 8-8 8s-5-1.6-6.42-4.04l-1.4-2.4c-.26-.46-.13-1.04.33-1.3.43-.25.98-.13 1.29.3L7 14.5z',
  inbox: 'M19 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2V5a2 2 0 0 0-2-2zm0 11h-4a3 3 0 0 1-6 0H5V5h14v9z',
  tools: 'M22.7 19l-9.1-9.1c.9-2.3.4-5-1.5-6.9-2-2-5-2.4-7.4-1.3L9 6 6 9 1.6 4.7C.4 7.1.9 10.1 2.9 12.1c1.9 1.9 4.6 2.4 6.9 1.5l9.1 9.1c.4.4 1 .4 1.4 0l2.3-2.3c.5-.4.5-1.1.1-1.4z',
  history: 'M13 3a9 9 0 0 0-9 9H1l3.89 3.89.07.14L9 12H6a7 7 0 1 1 7 7 6.95 6.95 0 0 1-5-2.09l-1.42 1.42A8.95 8.95 0 0 0 13 21a9 9 0 0 0 0-18zm-1 5v5l4.28 2.54.72-1.21-3.5-2.08V8z',
  sad: 'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm-3.5 6a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3zm7 0a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3zm-7.2 9.6c.8-1.5 2.1-2.1 3.7-2.1s2.9.6 3.7 2.1l-1.3 1c-.6-1-1.4-1.4-2.4-1.4s-1.8.4-2.4 1.4z',
  construction: 'M13.8 3l6.2 6.2-2 2-1.2-1.2-2 2 1.2 1.2-2 2-6.2-6.2 2-2 1.2 1.2 2-2-1.2-1.2 2-2zM4 17l6-6 3 3-6 6H4v-3z',
  check: 'M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z',
  send: 'M2.01 21L23 12 2.01 3 2 10l15 2-15 2z',
  // category icons
  electrical: 'M7 2v11h3v9l7-12h-4l4-8z',
  plumbing: 'M22 12h-4V8a4 4 0 0 0-8 0v1H8a2 2 0 0 0-2 2v2H4a2 2 0 0 0-2 2v3h8v-3a2 2 0 0 0-2-2V11h2a4 4 0 0 0 8 0v-1h4v2z',
  carpentry: 'M3 17.25V21h3.75L17.8 9.94l-3.75-3.75L3 17.25zM20.71 7.04a1 1 0 0 0 0-1.41l-2.34-2.34a1 1 0 0 0-1.41 0l-1.83 1.83 3.75 3.75 1.83-1.83z',
  painting: 'M18 4V3a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v4a1 1 0 0 0 1 1h12a1 1 0 0 0 1-1V6h1v4H9v11a1 1 0 0 0 1 1h2a1 1 0 0 0 1-1v-9h8V4h-3z',
  cooling: 'M12 2a1 1 0 0 1 1 1v3.59l2.3-2.3a1 1 0 1 1 1.4 1.42L13 9.41V12h2.59l3.7-3.71a1 1 0 1 1 1.42 1.4L18.41 12H22a1 1 0 1 1 0 2h-3.59l2.3 2.29a1 1 0 1 1-1.42 1.42L15.59 14H13v2.59l3.71 3.7a1 1 0 1 1-1.4 1.42L13 19.4V22a1 1 0 1 1-2 0v-2.59l-2.3 2.3a1 1 0 1 1-1.4-1.42l3.7-3.7V14H8.41l-3.7 3.71a1 1 0 1 1-1.42-1.42L5.59 14H2a1 1 0 1 1 0-2h3.59l-2.3-2.3a1 1 0 1 1 1.42-1.4L8.41 12H11V9.41L7.3 5.7a1 1 0 1 1 1.4-1.4l2.3 2.3V3a1 1 0 0 1 1-1z',
  appliances: 'M18 2.01L6 2a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V4a2 2 0 0 0-2-1.99zM18 20H6V4h12v16zM12 7a4 4 0 1 1 0 8 4 4 0 0 1 0-8zm0 2a2 2 0 1 0 0 4 2 2 0 0 0 0-4z',
  maintenance: 'M14.7 6.3a4.5 4.5 0 0 0-6 5.37L3 17.37V21h3.63l5.7-5.7a4.5 4.5 0 0 0 5.37-6l-2.83 2.83-2.12-2.12-2.83-2.83 2.83-2.83z',
} as Record<string, string>

export function Icon({ name, size = 20, style }: { name: keyof typeof P | string; size?: number; style?: React.CSSProperties }) {
  const d = P[name] || P.maintenance
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="currentColor" style={{ flexShrink: 0, ...style }} aria-hidden="true">
      <path d={d} />
    </svg>
  )
}

// Fractional star rating: gray stars behind, amber stars clipped to the exact percentage.
export function Stars({ rating, size = 16 }: { rating: number; size?: number }) {
  const pct = Math.max(0, Math.min(100, (rating / 5) * 100))
  const row = (color: string) => (
    <span style={{ display: 'inline-flex', gap: 1, color }}>
      {[0, 1, 2, 3, 4].map((i) => <Icon key={i} name="star" size={size} />)}
    </span>
  )
  return (
    // direction:ltr on both layers so the overlay clip aligns with the base row
    <span dir="ltr" style={{ position: 'relative', display: 'inline-block', lineHeight: 0, direction: 'ltr' }} aria-label={`التقييم ${rating.toFixed(1)} من 5`}>
      {row('#d4d4d8')}
      <span style={{ position: 'absolute', inset: 0, overflow: 'hidden', width: `${pct}%`, direction: 'ltr' }}>{row('#f59e0b')}</span>
    </span>
  )
}
