import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api, errorMessage, fmtDate, DAY_NAMES } from '../api'
import type { CraftsmanDetails } from '../types'
import { Avatar, EmptyState, Loading, RatingStars } from '../components/bits'
import { ReportModal } from '../components/ReportModal'
import { useAuth } from '../auth'

export default function CraftsmanProfilePage() {
  const { id } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const [c, setC] = useState<CraftsmanDetails | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [reportTarget, setReportTarget] = useState<{ targetType: string; craftsmanProfileId?: number; reviewId?: number; label: string } | null>(null)
  const [reportSent, setReportSent] = useState(false)

  useEffect(() => {
    api.get<CraftsmanDetails>(`/api/craftsmen/${id}`)
      .then((r) => setC(r.data))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }, [id])

  if (loading) return <Loading />
  if (error || !c) return <div className="container" style={{ padding: 40 }}><EmptyState icon="sad" text={error || 'الحرفي غير موجود'} /></div>

  const book = () => {
    if (!user) return navigate('/login')
    navigate(`/book/${c.id}`)
  }

  return (
    <div className="container" style={{ padding: '32px 16px' }}>
      <div className="grid" style={{ gridTemplateColumns: '1fr 2fr', alignItems: 'start' }}>
        <div className="card" style={{ textAlign: 'center' }}>
          <Avatar name={c.fullName} url={c.profileImageUrl} size={96} />
          <h2 className="mt">{c.fullName}</h2>
          <p className="hint">{c.profession}</p>
          <RatingStars rating={c.averageRating} count={c.reviewCount} />
          <div className="mt mb">
            <div className="chips" style={{ justifyContent: 'center' }}>
              {c.categories.map((cat) => <span key={cat.id} className="chip">{cat.name}</span>)}
            </div>
          </div>
          <p className="hint">{c.city} - {c.area} · يخدم حتى {c.serviceRadiusKm} كم</p>
          <p className="hint">خبرة {c.experienceYears} سنة · عضو منذ {fmtDate(c.memberSince)}</p>
          <button className="btn btn-primary mt" style={{ width: '100%' }} onClick={book}>احجز الآن</button>
          {user && user.craftsmanProfileId !== c.id && (
            <button className="btn mt" style={{ width: '100%' }} onClick={() => setReportTarget({ targetType: 'Craftsman', craftsmanProfileId: c.id, label: c.fullName })}>إبلاغ عن هذا الصنايعي</button>
          )}
          {reportSent && <p className="hint mt" style={{ color: 'var(--success, green)' }}>تم إرسال البلاغ، شكرًا لك</p>}
        </div>

        <div className="grid" style={{ gap: 18 }}>
          {c.description && (
            <div className="card">
              <h3 className="mb">نبذة</h3>
              <p>{c.description}</p>
              {c.skills && <p className="hint mt">المهارات: {c.skills}</p>}
            </div>
          )}

          {c.availability.length > 0 && (
            <div className="card">
              <h3 className="mb">مواعيد العمل</h3>
              <div className="chips">
                {c.availability.filter(a => a.isAvailable).map((a, i) => (
                  <span key={i} className="chip chip-gray">{DAY_NAMES[a.dayOfWeek]}: {a.startTime} - {a.endTime}</span>
                ))}
              </div>
            </div>
          )}

          <div className="card">
            <h3 className="mb">معرض الأعمال ({c.portfolio.length})</h3>
            {c.portfolio.length === 0 ? <p className="hint">لم يضف الحرفي أعمالاً بعد</p> : (
              <div className="gallery">
                {c.portfolio.map((p) => (
                  <figure key={p.id}>
                    <img src={p.imageUrl} alt={p.title || 'عمل سابق'} loading="lazy" />
                    {p.title && <figcaption className="hint" style={{ textAlign: 'center' }}>{p.title}</figcaption>}
                  </figure>
                ))}
              </div>
            )}
          </div>

          <div className="card">
            <h3 className="mb">التقييمات ({c.reviewCount})</h3>
            {c.recentReviews.length === 0 ? <p className="hint">لا توجد تقييمات بعد</p> : (
              <div className="grid" style={{ gap: 14 }}>
                {c.recentReviews.map((r) => (
                  <div key={r.id} style={{ borderBottom: '1px solid var(--border)', paddingBottom: 12 }}>
                    <div className="row between">
                      <strong>{r.customerName}</strong>
                      <span className="hint">{fmtDate(r.createdAt)}</span>
                    </div>
                    <RatingStars rating={r.rating} />
                    {r.comment && <p>{r.comment}</p>}
                    {user && (
                      <button className="btn-link hint" style={{ background: 'none', border: 'none', cursor: 'pointer', padding: 0 }} onClick={() => setReportTarget({ targetType: 'Review', reviewId: r.id, label: 'هذا التقييم' })}>إبلاغ</button>
                    )}
                  </div>
                ))}
              </div>
            )}
          </div>
        </div>
      </div>
      {reportTarget && <ReportModal target={reportTarget} onClose={(sent) => { setReportTarget(null); if (sent) setReportSent(true) }} />}
    </div>
  )
}
