import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { api, errorMessage, DAY_NAMES } from '../api'
import type { BookingDto, CraftsmanDetails } from '../types'
import { Loading } from '../components/bits'
import { useAuth } from '../auth'

const STEPS = ['الخدمة', 'التفاصيل', 'الموعد', 'العنوان', 'المراجعة']

export default function BookService() {
  const { id } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const [c, setC] = useState<CraftsmanDetails | null>(null)
  const [step, setStep] = useState(0)
  const [categoryId, setCategoryId] = useState(0)
  const [description, setDescription] = useState('')
  const [files, setFiles] = useState<FileList | null>(null)
  const [date, setDate] = useState('')
  const [time, setTime] = useState('10:00')
  const [address, setAddress] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!user) { navigate('/login'); return }
    api.get<CraftsmanDetails>(`/api/craftsmen/${id}`).then((r) => setC(r.data)).catch((e) => setError(errorMessage(e)))
  }, [id, user, navigate])

  if (!c && !error) return <Loading />
  if (!c) return <div className="container" style={{ padding: 40 }}><div className="alert alert-error">{error}</div></div>

  const tomorrow = new Date(Date.now() + 86400000).toISOString().slice(0, 10)
  const daySlots = date ? c.availability.filter((a) => a.dayOfWeek === new Date(date + 'T00:00:00').getDay() && a.isAvailable) : []
  const isUnavailableDate = date && c.unavailableDates.includes(date)

  const next = () => {
    setError('')
    if (step === 0 && !categoryId) return setError('اختر نوع الخدمة')
    if (step === 1 && description.trim().length < 5) return setError('اكتب وصفاً واضحاً للمشكلة (٥ أحرف على الأقل)')
    if (step === 2) {
      if (!date) return setError('اختر التاريخ')
      if (date < tomorrow) return setError('اختر تاريخاً مستقبلياً')
      if (isUnavailableDate) return setError('الصنايعي غير متاح في هذا اليوم')
      if (daySlots.length > 0 && !daySlots.some((a) => a.startTime <= time && time < a.endTime))
        return setError(`الوقت خارج مواعيد العمل (${daySlots.map((a) => `${a.startTime}-${a.endTime}`).join('، ')})`)
    }
    if (step === 3 && address.trim().length < 5) return setError('اكتب العنوان بوضوح')
    setStep(step + 1)
  }

  const submit = async () => {
    setBusy(true); setError('')
    try {
      const r = await api.post<BookingDto>('/api/bookings', {
        craftsmanProfileId: c.id, serviceCategoryId: categoryId, description,
        preferredDate: date, preferredTime: time, serviceAddress: address,
      })
      if (files) {
        for (let i = 0; i < Math.min(files.length, 5); i++) {
          const fd = new FormData()
          fd.append('file', files[i])
          await api.post(`/api/bookings/${r.data.id}/attachments`, fd)
        }
      }
      navigate(`/bookings/${r.data.id}`, { state: { created: true } })
    } catch (err) { setError(errorMessage(err)); setBusy(false) }
  }

  return (
    <div className="container" style={{ maxWidth: 620, padding: '32px 16px' }}>
      <div className="card">
        <h2 className="section-title">حجز خدمة لدى {c.fullName}</h2>
        <div className="tabs mt mb">
          {STEPS.map((s, i) => <span key={s} className={`tab ${i === step ? 'active' : ''}`} style={{ cursor: 'default' }}>{i + 1}. {s}</span>)}
        </div>
        {error && <div className="alert alert-error">{error}</div>}

        {step === 0 && (
          <div className="field"><label>ما نوع الخدمة المطلوبة؟</label>
            <div className="chips">
              {c.categories.map((cat) => (
                <button key={cat.id} className={`tab ${categoryId === cat.id ? 'active' : ''}`} onClick={() => setCategoryId(cat.id)}>{cat.name}</button>
              ))}
            </div></div>
        )}
        {step === 1 && (
          <>
            <div className="field"><label>اشرح المشكلة أو العمل المطلوب</label>
              <textarea rows={4} value={description} onChange={(e) => setDescription(e.target.value)}
                placeholder="مثال: عطل في لوحة الكهرباء الرئيسية وانقطاع متكرر…" /></div>
            <div className="field"><label>صور توضيحية (اختياري، حتى ٥ صور)</label>
              <input type="file" accept="image/jpeg,image/png,image/webp" multiple onChange={(e) => setFiles(e.target.files)} /></div>
          </>
        )}
        {step === 2 && (
          <div className="grid grid-2">
            <div className="field"><label>اليوم المفضل</label>
              <input type="date" min={tomorrow} value={date} onChange={(e) => setDate(e.target.value)} /></div>
            <div className="field"><label>الوقت المفضل</label>
              <input type="time" value={time} onChange={(e) => setTime(e.target.value)} /></div>
            {date && daySlots.length > 0 && <p className="hint">مواعيد عمل الصنايعي يوم {DAY_NAMES[new Date(date + 'T00:00:00').getDay()]}: {daySlots.map((a) => `${a.startTime} - ${a.endTime}`).join('، ')}</p>}
            {isUnavailableDate && <p className="alert alert-error">الصنايعي غير متاح في هذا اليوم</p>}
          </div>
        )}
        {step === 3 && (
          <div className="field"><label>عنوان تنفيذ الخدمة</label>
            <textarea rows={2} value={address} onChange={(e) => setAddress(e.target.value)} placeholder="المدينة، المنطقة، الشارع، رقم العقار…" /></div>
        )}
        {step === 4 && (
          <div className="card" style={{ background: 'var(--bg)' }}>
            <h3 className="mb">مراجعة الطلب</h3>
            <p><strong>الصنايعي:</strong> {c.fullName} ({c.profession})</p>
            <p><strong>الخدمة:</strong> {c.categories.find((x) => x.id === categoryId)?.name}</p>
            <p><strong>الموعد:</strong> {date} في {time}</p>
            <p><strong>العنوان:</strong> {address}</p>
            <p><strong>الوصف:</strong> {description}</p>
            {files && files.length > 0 && <p><strong>المرفقات:</strong> {files.length} صورة</p>}
          </div>
        )}

        <div className="row between mt">
          <button className="btn btn-ghost" disabled={step === 0 || busy} onClick={() => setStep(step - 1)}>رجوع</button>
          {step < 4
            ? <button className="btn btn-primary" onClick={next}>التالي</button>
            : <button className="btn btn-primary" disabled={busy} onClick={submit}>{busy ? 'جارٍ الإرسال…' : 'تأكيد الحجز'}</button>}
        </div>
      </div>
    </div>
  )
}
