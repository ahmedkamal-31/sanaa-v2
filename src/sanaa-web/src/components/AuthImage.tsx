import { useEffect, useState } from 'react'
import { api } from '../api'

// Renders an image that lives behind an authorized endpoint (e.g. booking attachments)
export default function AuthImage({ src, alt }: { src: string; alt: string }) {
  const [url, setUrl] = useState<string | null>(null)
  const [failed, setFailed] = useState(false)
  useEffect(() => {
    let objectUrl: string | null = null
    let alive = true
    api.get(src, { responseType: 'blob' })
      .then((r) => { objectUrl = URL.createObjectURL(r.data); if (alive) setUrl(objectUrl) })
      .catch(() => alive && setFailed(true))
    return () => { alive = false; if (objectUrl) URL.revokeObjectURL(objectUrl) }
  }, [src])
  if (failed) return null
  if (!url) return <div className="img-placeholder" style={{ width: 120, height: 90, background: '#f1f5f9', borderRadius: 8 }} />
  return <img src={url} alt={alt} />
}
