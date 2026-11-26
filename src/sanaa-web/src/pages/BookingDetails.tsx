import { Icon } from '../components/icons'
import AuthImage from '../components/AuthImage'
import { useEffect, useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom'
import { api, errorMessage, fmtDate, fmtDateTime } from '../api'
import type { BookingDto } from '../types'
import { Avatar, ConfirmModal, Loading, StatusBadge } from '../components/bits'
import { useAuth } from '../auth'

const FLOW = ['Pending', 'Accepted', 'Confirmed', 'InProgress', 'Completed']

export default function BookingDetails() {
  const { id } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [b, setB] = useState<BookingDto | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [showCancel, setShowCancel] = useState(false)
  const [cancelReason, setCancelReason] = useState('')
  const [rating, setRating] = useState(5)
  const [comment, setComment] = useState('')
  const [msg, setMsg] = useState((location.state as { created?: boolean })?.created ? 'تم إرسال طلب الحجز بنجاح! سيصلك إشعار عند رد الصنايعي.' : '')

  const load = () => api.get<BookingDto>(`/api/bookings/${id}`).then((r) => setB(r.data)).catch((e) => setError(errorMessage(e))).finally(() => setLoading(false))
  useEffect(() => { if (!user) navigate('/login'); else load() }, [id, user])

  if (loading) return <Loading />
  if (error || !b) return <div className="container" style={{ padding: 40 }}><div className="alert alert-error">{error || 'الحجز غير موجود'}</div></div>

  const isCustomer = user?.id === b.customerId
  const canCancel = ['Pending', 'Accepted', 'Confirmed'].includes(b.status)
  const doneIndex = FLOW.indexOf(b.status)

  const cancel = async () => {
    try {
      await api.put(`/api/bookings/${b.id}/cancel`, { reason: cancelReason })
      setShowCancel(false); load()
    } catch (e) { setError(errorMessage(e)) }
  }

  const submitReview = async () => {
    try {
      await api.post('/api/reviews', { bookingId: b.id, rating, comment })
      setMsg('شكراً! تم إرسال تقييمك'); load()
    } catch (e) { setError(errorMessage(e)) }
  }

  const openChat = async () => {
    try {
      const r = await api.post('/api/conversations', { craftsmanProfileId: b.craftsmanProfileId })
      navigate(`/messages/${r.data.id}`)
    } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="container" style={{ maxWidth: 760, padding: '32px 16px' }}>
      {msg && <div className="alert alert-success">{msg}</div>}
      {error && <div className="alert alert-error">{error}</div>}
      <div className="card mb">
        <div className="row between mb">
          <h2>حجز رقم #{b.id}</h2>
          <StatusBadge status={b.status} />
        </div>
        <div className="row mb">
          <Avatar name={isCustomer ? b.craftsmanName : b.customerName} url={isCustomer ? b.craftsmanImage : undefined} size={52} />
          <div>
            <strong>{isCustomer ? b.craftsmanName : b.customerName}</strong>
            <div className="hint">{isCustomer ? b.profession : 'العميل'}{isCustomer === false && b.customerPhone && ` · ${b.customerPhone}`}</div>
          </div>
        </div>
        <p><strong>الخدمة:</strong> {b.categoryName}</p>
        <p><strong>الموعد:</strong> {fmtDate(b.preferredDate)} في {b.preferredTime}</p>
        <p><strong>العنوان:</strong> {b.serviceAddress}</p>
        <p><strong>الوصف:</strong> {b.description}</p>
        {b.attachments.length > 0 && (
          <div className="gallery mt">{b.attachments.map((a) => <AuthImage key={a} src={a} alt="مرفق" />)}</div>
        )}
        {b.rejectionReason && <p className="alert alert-error mt">سبب الرفض: {b.rejectionReason}</p>}
        {b.cancellationReason && <p className="alert alert-info mt">سبب الإلغاء: {b.cancellationReason}</p>}

        <h3 className="mt mb">مسار الحجز</h3>
        <ul className="timeline">
          {FLOW.map((s, i) => (
            <li key={s} className={i <= doneIndex ? 'done' : ''}>
              {{ Pending: 'تم إرسال الطلب', Accepted: 'قبول الصنايعي', Confirmed: 'تأكيد الموعد', InProgress: 'تنفيذ العمل', Completed: 'اكتمال الخدمة' }[s]}
              {i === doneIndex && <span className="hint"> — الحالة الحالية</span>}
            </li>
          ))}
        </ul>

        <div className="row mt">
          {isCustomer && (
            <button className="btn btn-outline" onClick={openChat}>محادثة مع الصنايعي</button>
          )}
          {canCancel && <button className="btn btn-danger" onClick={() => setShowCancel(true)}>إلغاء الحجز</button>}
        </div>
      </div>

      {isCustomer && b.status === 'Completed' && !b.hasReview && (
        <div className="card">
          <h3 className="mb">قيّم الخدمة</h3>
          <div className="field">
            <div className="stars" style={{ fontSize: 30, cursor: 'pointer' }}>
              {[1, 2, 3, 4, 5].map((i) => (
                <span key={i} onClick={() => setRating(i)} style={{ cursor: 'pointer' }}>
                  <Icon name="star" size={26} style={{ color: i <= rating ? '#f59e0b' : '#d4d4d8' }} />
                </span>
              ))}
            </div>
          </div>
          <div className="field"><textarea rows={3} placeholder="حدثنا عن تجربتك (اختياري)" value={comment} onChange={(e) => setComment(e.target.value)} /></div>
          <button className="btn btn-primary" onClick={submitReview}>إرسال التقييم</button>
        </div>
      )}

      {showCancel && (
        <div className="modal-back" onClick={() => setShowCancel(false)}>
          <div className="modal" onClick={(e) => e.stopPropagation()}>
            <h3 className="mb">إلغاء الحجز</h3>
            <div className="field"><label>سبب الإلغاء (اختياري)</label>
              <input value={cancelReason} onChange={(e) => setCancelReason(e.target.value)} /></div>
            <div className="row" style={{ justifyContent: 'flex-end' }}>
              <button className="btn btn-ghost" onClick={() => setShowCancel(false)}>تراجع</button>
              <button className="btn btn-danger" onClick={cancel}>تأكيد الإلغاء</button>
            </div>
          </div>
        </div>
      )}
    </div>
  )
}
