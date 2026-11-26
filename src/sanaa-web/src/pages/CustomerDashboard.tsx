import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, errorMessage, fmtDate } from '../api'
import type { BookingDto, PagedResult } from '../types'
import { EmptyState, Loading, StatusBadge, Avatar } from '../components/bits'
import { useAuth } from '../auth'

const TABS = ['', 'Pending', 'Accepted,Confirmed', 'InProgress', 'Completed', 'Cancelled,Rejected']
const TAB_LABELS = ['الكل', 'في الانتظار', 'مؤكدة', 'قيد التنفيذ', 'مكتملة', 'ملغية/مرفوضة']

export default function CustomerDashboard() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [tab, setTab] = useState(0)
  const [data, setData] = useState<PagedResult<BookingDto> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!user) { navigate('/login'); return }
    setLoading(true)
    const statuses = TABS[tab]
    const query = statuses ? statuses.split(',').map((s) => `status=${s}`).join('&') : ''
    // fetch each status group (API accepts single status) - fetch all when empty
    const fetchAll = async () => {
      if (!statuses) return api.get<PagedResult<BookingDto>>('/api/bookings/my?pageSize=50')
      const parts = statuses.split(',')
      const results = await Promise.all(parts.map((s) => api.get<PagedResult<BookingDto>>(`/api/bookings/my?status=${s}&pageSize=50`)))
      const items = results.flatMap((r) => r.data.items).sort((a, b) => b.createdAt.localeCompare(a.createdAt))
      return { data: { items, page: 1, pageSize: 50, totalCount: items.length, totalPages: 1 } }
    }
    fetchAll()
      .then((r) => setData(r.data))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }, [tab, user, navigate])

  if (!user) return null

  return (
    <div className="container" style={{ padding: '32px 16px' }}>
      <div className="row between mb">
        <div>
          <h2 className="section-title">أهلاً، {user.fullName} </h2>
          <p className="section-sub">تابع حجوزاتك واطلب خدمات جديدة</p>
        </div>
        <Link to="/search" className="btn btn-primary">+ احجز خدمة جديدة</Link>
      </div>

      <div className="tabs">
        {TAB_LABELS.map((l, i) => <button key={l} className={`tab ${tab === i ? 'active' : ''}`} onClick={() => setTab(i)}>{l}</button>)}
      </div>

      {loading ? <Loading /> : error ? <div className="alert alert-error">{error}</div> :
        !data || data.items.length === 0 ? (
          <EmptyState icon="tools" text="لا توجد حجوزات هنا بعد" action={<Link to="/search" className="btn btn-outline">ابحث عن صنايعي</Link>} />
        ) : (
          <div className="grid" style={{ gap: 14 }}>
            {data.items.map((b) => (
              <div key={b.id} className="card row between" style={{ padding: 16 }}>
                <div className="row">
                  <Avatar name={b.craftsmanName} url={b.craftsmanImage} size={46} />
                  <div>
                    <strong>{b.craftsmanName}</strong> <span className="hint">({b.categoryName})</span>
                    <div className="hint">{fmtDate(b.preferredDate)} · {b.preferredTime} · حجز رقم #{b.id}</div>
                  </div>
                </div>
                <div className="row">
                  <StatusBadge status={b.status} />
                  <Link className="btn btn-outline btn-sm" to={`/bookings/${b.id}`}>التفاصيل</Link>
                </div>
              </div>
            ))}
          </div>
        )}
    </div>
  )
}
