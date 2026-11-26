import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, errorMessage, fmtDateTime } from '../api'
import type { NotificationDto, PagedResult } from '../types'
import { EmptyState, Loading } from '../components/bits'
import { useAuth } from '../auth'

export default function Notifications() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [items, setItems] = useState<NotificationDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = () => api.get('/api/notifications?pageSize=50')
    .then((r) => setItems(r.data.result.items))
    .catch((e) => setError(errorMessage(e)))
    .finally(() => setLoading(false))

  useEffect(() => { if (!user) navigate('/login'); else load() }, [user, navigate])

  const markAll = async () => { await api.put('/api/notifications/read-all'); load() }

  if (loading) return <Loading />

  return (
    <div className="container" style={{ maxWidth: 640, padding: '32px 16px' }}>
      <div className="row between mb">
        <h2 className="section-title">الإشعارات</h2>
        {items.some((n) => !n.isRead) && <button className="btn btn-ghost btn-sm" onClick={markAll}>تعليم الكل كمقروء</button>}
      </div>
      {error && <div className="alert alert-error">{error}</div>}
      {items.length === 0 ? <EmptyState icon="bell" text="لا توجد إشعارات" /> : (
        <div className="grid" style={{ gap: 10 }}>
          {items.map((n) => (
            <div key={n.id} className="card" style={{ padding: 14, opacity: n.isRead ? 0.75 : 1, borderInlineStart: n.isRead ? 'none' : '3px solid var(--primary)' }}>
              <div className="row between">
                <strong>{n.title}</strong>
                <span className="hint">{fmtDateTime(n.createdAt)}</span>
              </div>
              <p className="hint">{n.body}</p>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}
