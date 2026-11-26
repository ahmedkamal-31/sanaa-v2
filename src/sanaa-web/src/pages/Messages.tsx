import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, errorMessage, fmtDateTime } from '../api'
import type { ConversationDto } from '../types'
import { Avatar, EmptyState, Loading } from '../components/bits'
import { useAuth } from '../auth'

export default function Messages() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [convs, setConvs] = useState<ConversationDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!user) { navigate('/login'); return }
    api.get<ConversationDto[]>('/api/conversations')
      .then((r) => setConvs(r.data))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }, [user, navigate])

  if (loading) return <Loading />

  return (
    <div className="container" style={{ maxWidth: 640, padding: '32px 16px' }}>
      <h2 className="section-title mb">المحادثات</h2>
      {error && <div className="alert alert-error">{error}</div>}
      {convs.length === 0 ? <EmptyState icon="chat" text="لا توجد محادثات بعد" /> : (
        <div className="grid" style={{ gap: 10 }}>
          {convs.map((c) => (
            <Link key={c.id} to={`/messages/${c.id}`} className="card row between" style={{ padding: 14, color: 'inherit' }}>
              <div className="row">
                <Avatar name={c.otherName} url={c.otherImage} size={44} />
                <div>
                  <strong>{c.otherName}</strong>
                  <div className="hint" style={{ maxWidth: 320, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                    {c.lastMessage || 'ابدأ المحادثة'}
                  </div>
                </div>
              </div>
              <div style={{ textAlign: 'left' }}>
                {c.lastMessageAt && <div className="hint">{fmtDateTime(c.lastMessageAt)}</div>}
                {c.unreadCount > 0 && <span className="badge badge-InProgress">{c.unreadCount} جديد</span>}
              </div>
            </Link>
          ))}
        </div>
      )}
    </div>
  )
}
