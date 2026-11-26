import { Icon } from '../components/icons'
import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, errorMessage, fmtDate, DAY_NAMES } from '../api'
import type { BookingDto, PagedResult, CategoryDto, AvailabilitySlot, PortfolioItem } from '../types'
import { EmptyState, Loading, RatingStars, StatusBadge } from '../components/bits'
import { useAuth } from '../auth'

export default function CraftsmanDashboard() {
  const { user, refresh } = useAuth()
  const navigate = useNavigate()
  const [tab, setTab] = useState('requests')
  const [bookings, setBookings] = useState<BookingDto[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [msg, setMsg] = useState('')

  const load = () => {
    setLoading(true)
    api.get<PagedResult<BookingDto>>('/api/bookings/my?pageSize=50')
      .then((r) => setBookings(r.data.items))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }
  useEffect(() => {
    if (!user) { navigate('/login'); return }
    if (user.role !== 'Craftsman') { navigate('/dashboard'); return }
    load()
  }, [user, navigate])

  if (!user) return null

  const act = async (id: number, action: string, body?: object) => {
    try {
      await api.put(`/api/bookings/${id}/${action}`, body ?? {})
      setMsg('تم تحديث الحجز'); load()
    } catch (e) { setError(errorMessage(e)) }
  }

  const pending = bookings.filter((b) => b.status === 'Pending')
  const active = bookings.filter((b) => ['Accepted', 'Confirmed', 'InProgress'].includes(b.status))
  const done = bookings.filter((b) => ['Completed', 'Cancelled', 'Rejected'].includes(b.status))

  const TABS: [string, string][] = [['requests', `الطلبات (${pending.length})`], ['active', `النشطة (${active.length})`], ['history', 'السجل'], ['availability', 'المواعيد'], ['portfolio', 'معرض الأعمال'], ['profile', 'ملفي']]

  return (
    <div className="container" style={{ padding: '32px 16px' }}>
      <div className="row between mb">
        <div>
          <h2 className="section-title">لوحة الصنايعي</h2>
          <p className="section-sub">أهلاً {user.fullName}</p>
        </div>
        {user.approvalStatus === 'Pending' && <span className="badge badge-Pending">حسابك قيد المراجعة من الإدارة</span>}
        {user.approvalStatus === 'Rejected' && <span className="badge badge-Rejected">تم رفض الحساب — تواصل مع الإدارة</span>}
        {user.approvalStatus === 'Approved' && <span className="badge badge-Completed">حساب معتمد</span>}
      </div>
      {msg && <div className="alert alert-success">{msg}</div>}
      {error && <div className="alert alert-error">{error}</div>}

      <div className="grid grid-4 mb">
        <div className="card stat"><div className="num">{bookings.length}</div><div className="lbl">إجمالي الحجوزات</div></div>
        <div className="card stat"><div className="num">{pending.length}</div><div className="lbl">طلبات بانتظار الرد</div></div>
        <div className="card stat"><div className="num">{active.length}</div><div className="lbl">حجوزات نشطة</div></div>
        <div className="card stat"><div className="num">{done.filter((b) => b.status === 'Completed').length}</div><div className="lbl">أعمال مكتملة</div></div>
      </div>

      <div className="tabs">
        {TABS.map(([k, l]) => <button key={k} className={`tab ${tab === k ? 'active' : ''}`} onClick={() => setTab(k)}>{l}</button>)}
      </div>

      {loading ? <Loading /> : (
        <>
          {tab === 'requests' && (pending.length === 0 ? <EmptyState icon="inbox" text="لا توجد طلبات جديدة" /> : (
            <div className="grid" style={{ gap: 14 }}>
              {pending.map((b) => (
                <div key={b.id} className="card">
                  <div className="row between">
                    <div>
                      <strong>{b.customerName}</strong> — {b.categoryName}
                      <div className="hint">{fmtDate(b.preferredDate)} · {b.preferredTime} · {b.serviceAddress}</div>
                      <p className="mt">{b.description}</p>
                    </div>
                    <div className="row">
                      <button className="btn btn-primary btn-sm" onClick={() => act(b.id, 'accept')}>قبول</button>
                      <button className="btn btn-danger btn-sm" onClick={() => {
                        const reason = prompt('سبب الرفض (اختياري):')
                        if (reason !== null) act(b.id, 'reject', { reason })
                      }}>رفض</button>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          ))}

          {tab === 'active' && (active.length === 0 ? <EmptyState icon="tools" text="لا توجد حجوزات نشطة" /> : (
            <div className="grid" style={{ gap: 14 }}>
              {active.map((b) => (
                <div key={b.id} className="card">
                  <div className="row between">
                    <div>
                      <strong>{b.customerName}</strong> — {b.categoryName} <StatusBadge status={b.status} />
                      <div className="hint">{fmtDate(b.preferredDate)} · {b.preferredTime} · {b.serviceAddress}</div>
                      {b.customerPhone && <div className="hint">{b.customerPhone}</div>}
                    </div>
                    <div className="row">
                      {b.status === 'Accepted' && <button className="btn btn-primary btn-sm" onClick={() => act(b.id, 'confirm')}>تأكيد الموعد</button>}
                      {b.status === 'Confirmed' && <button className="btn btn-primary btn-sm" onClick={() => act(b.id, 'start')}>بدء العمل</button>}
                      {b.status === 'InProgress' && <button className="btn btn-primary btn-sm" onClick={() => act(b.id, 'complete')}>إنهاء العمل</button>}
                      <button className="btn btn-danger btn-sm" onClick={() => {
                        const reason = prompt('سبب الإلغاء (اختياري):')
                        if (reason !== null) act(b.id, 'cancel', { reason })
                      }}>إلغاء</button>
                    </div>
                  </div>
                </div>
              ))}
            </div>
          ))}

          {tab === 'history' && (done.length === 0 ? <EmptyState icon="history" text="لا يوجد سجل بعد" /> : (
            <div className="card table-wrap">
              <table>
                <thead><tr><th>العميل</th><th>الخدمة</th><th>التاريخ</th><th>الحالة</th></tr></thead>
                <tbody>
                  {done.map((b) => (
                    <tr key={b.id}><td>{b.customerName}</td><td>{b.categoryName}</td><td>{fmtDate(b.preferredDate)}</td><td><StatusBadge status={b.status} /></td></tr>
                  ))}
                </tbody>
              </table>
            </div>
          ))}

          {tab === 'availability' && <AvailabilityEditor onSaved={() => setMsg('تم حفظ المواعيد')} />}
          {tab === 'portfolio' && <PortfolioManager />}
          {tab === 'profile' && <ProfileEditor onSaved={async () => { await refresh(); setMsg('تم حفظ الملف') }} />}
        </>
      )}
    </div>
  )
}

function AvailabilityEditor({ onSaved }: { onSaved: () => void }) {
  const { user } = useAuth()
  const [slots, setSlots] = useState<AvailabilitySlot[]>([])
  const [unavailable, setUnavailable] = useState<string[]>([])
  const [newDate, setNewDate] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    if (!user?.craftsmanProfileId) return
    api.get(`/api/craftsmen/${user.craftsmanProfileId}`).then((r) => {
      setSlots(r.data.availability)
      setUnavailable(r.data.unavailableDates)
    }).catch(() => {})
  }, [user])

  const toggleDay = (d: number) => {
    setSlots((prev) => prev.some((s) => s.dayOfWeek === d)
      ? prev.filter((s) => s.dayOfWeek !== d)
      : [...prev, { dayOfWeek: d, startTime: '09:00', endTime: '18:00', isAvailable: true }])
  }
  const setTime = (d: number, field: 'startTime' | 'endTime', v: string) =>
    setSlots((prev) => prev.map((s) => (s.dayOfWeek === d ? { ...s, [field]: v } : s)))

  const save = async () => {
    try {
      await api.put('/api/craftsmen/availability', { slots })
      onSaved()
    } catch (e) { setError(errorMessage(e)) }
  }

  const addUnavailable = async () => {
    if (!newDate) return
    try {
      await api.post('/api/craftsmen/unavailable-dates', { date: newDate })
      setUnavailable((p) => [...p, newDate].sort())
      setNewDate('')
    } catch (e) { setError(errorMessage(e)) }
  }
  const removeUnavailable = async (d: string) => {
    try {
      await api.delete(`/api/craftsmen/unavailable-dates/${d}`)
      setUnavailable((p) => p.filter((x) => x !== d))
    } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="card">
      <h3 className="mb">أيام وساعات العمل</h3>
      {error && <div className="alert alert-error">{error}</div>}
      {[0, 1, 2, 3, 4, 5, 6].map((d) => {
        const s = slots.find((x) => x.dayOfWeek === d)
        return (
          <div key={d} className="row mb">
            <label className="row" style={{ width: 110, cursor: 'pointer' }}>
              <input type="checkbox" checked={!!s} onChange={() => toggleDay(d)} /> {DAY_NAMES[d]}
            </label>
            {s && (
              <span className="row">
                من <input type="time" className="input" style={{ width: 120 }} value={s.startTime} onChange={(e) => setTime(d, 'startTime', e.target.value)} />
                إلى <input type="time" className="input" style={{ width: 120 }} value={s.endTime} onChange={(e) => setTime(d, 'endTime', e.target.value)} />
              </span>
            )}
          </div>
        )
      })}
      <button className="btn btn-primary" onClick={save}>حفظ المواعيد</button>

      <h3 className="mt mb">أيام الإجازات والإغلاق</h3>
      <div className="row mb">
        <input type="date" className="input" style={{ width: 180 }} value={newDate} onChange={(e) => setNewDate(e.target.value)} />
        <button className="btn btn-outline" onClick={addUnavailable}>إضافة يوم إجازة</button>
      </div>
      <div className="chips">
        {unavailable.map((d) => (
          <span key={d} className="chip chip-gray">{d} <button style={{ border: 'none', background: 'none', cursor: 'pointer', color: 'var(--danger)' }} onClick={() => removeUnavailable(d)}>✕</button></span>
        ))}
        {unavailable.length === 0 && <span className="hint">لا توجد أيام إجازة محددة</span>}
      </div>
    </div>
  )
}

function PortfolioManager() {
  const { user } = useAuth()
  const [items, setItems] = useState<PortfolioItem[]>([])
  const [title, setTitle] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

    const [editingId, setEditingId] = useState<number | null>(null)
  const [editTitle, setEditTitle] = useState('')
  const [editDesc, setEditDesc] = useState('')
  const saveEdit = async (id: number) => {
    try {
      await api.put(`/api/craftsmen/portfolio/${id}`, { title: editTitle, description: editDesc })
      setEditingId(null)
      load()
    } catch { setError('تعذر حفظ التعديل') }
  }
const load = () => {
    if (!user?.craftsmanProfileId) return
    api.get<PortfolioItem[]>(`/api/craftsmen/${user.craftsmanProfileId}/portfolio`).then((r) => setItems(r.data)).catch(() => {})
  }
  useEffect(load, [user])

  const upload = async () => {
    if (!file) return setError('اختر صورة أولاً')
    setBusy(true); setError('')
    try {
      const fd = new FormData()
      fd.append('file', file)
      if (title) fd.append('title', title)
      await api.post('/api/craftsmen/portfolio', fd)
      setTitle(''); setFile(null); load()
    } catch (e) { setError(errorMessage(e)) } finally { setBusy(false) }
  }

  const remove = async (id: number) => {
    if (!confirm('حذف هذا العمل من المعرض؟')) return
    try { await api.delete(`/api/craftsmen/portfolio/${id}`); load() } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="card">
      <h3 className="mb">معرض الأعمال</h3>
      {error && <div className="alert alert-error">{error}</div>}
      <div className="row mb">
        <input className="input" style={{ maxWidth: 220 }} placeholder="عنوان العمل (اختياري)" value={title} onChange={(e) => setTitle(e.target.value)} />
        <input type="file" accept="image/jpeg,image/png,image/webp" onChange={(e) => setFile(e.target.files?.[0] || null)} />
        <button className="btn btn-primary" disabled={busy} onClick={upload}>{busy ? 'جارٍ الرفع…' : 'رفع صورة'}</button>
      </div>
      {items.length === 0 ? <p className="hint">ارفع صوراً من أعمالك السابقة لزيادة ثقة العملاء</p> : (
        <div className="gallery">
          {items.map((p) => (
            <figure key={p.id} style={{ position: 'relative' }}>
              <img src={p.imageUrl} alt={p.title || 'عمل'} />
              {editingId === p.id ? (
                <figcaption style={{ display: 'flex', flexDirection: 'column', gap: 4, marginTop: 4 }}>
                  <input className="input" placeholder="عنوان العمل" value={editTitle} onChange={(e) => setEditTitle(e.target.value)} />
                  <input className="input" placeholder="وصف (اختياري)" value={editDesc} onChange={(e) => setEditDesc(e.target.value)} />
                  <div className="row" style={{ gap: 6 }}>
                    <button className="btn btn-primary btn-sm" onClick={() => saveEdit(p.id)}>حفظ</button>
                    <button className="btn btn-ghost btn-sm" onClick={() => setEditingId(null)}>إلغاء</button>
                  </div>
                </figcaption>
              ) : (
                <figcaption className="hint" style={{ textAlign: 'center' }}>
                  {p.title || ''}
                  <button className="btn btn-ghost btn-sm" style={{ marginInlineStart: 4 }} onClick={() => { setEditingId(p.id); setEditTitle(p.title || ''); setEditDesc(p.description || '') }}>تعديل</button>
                </figcaption>
              )}
              <button className="btn btn-danger btn-sm" style={{ position: 'absolute', top: 6, insetInlineStart: 6 }} onClick={() => remove(p.id)}>✕</button>
            </figure>
          ))}
        </div>
      )}
    </div>
  )
}

function ProfileEditor({ onSaved }: { onSaved: () => void }) {
  const { user } = useAuth()
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [form, setForm] = useState({ fullName: '', profession: '', description: '', skills: '', experienceYears: '0', city: '', area: '', serviceRadiusKm: '10', phone: '' })
  const [cats, setCats] = useState<number[]>([])
  const [error, setError] = useState('')
  const [imageMsg, setImageMsg] = useState('')

  useEffect(() => {
    api.get<CategoryDto[]>('/api/categories').then((r) => setCategories(r.data)).catch(() => {})
    if (!user?.craftsmanProfileId) return
    api.get(`/api/craftsmen/${user.craftsmanProfileId}`).then((r) => {
      const c = r.data
      setForm({ fullName: c.fullName, profession: c.profession, description: c.description || '', skills: c.skills || '', experienceYears: String(c.experienceYears), city: c.city, area: c.area, serviceRadiusKm: String(c.serviceRadiusKm), phone: user.phone || '' })
      setCats(c.categories.map((x: { id: number }) => x.id))
    }).catch(() => {})
  }, [user])

  const save = async () => {
    try {
      await api.put('/api/craftsmen/profile', { ...form, experienceYears: parseInt(form.experienceYears) || 0, serviceRadiusKm: parseInt(form.serviceRadiusKm) || 10, categoryIds: cats })
      onSaved()
    } catch (e) { setError(errorMessage(e)) }
  }

  const uploadImage = async (f: File) => {
    try {
      const fd = new FormData()
      fd.append('file', f)
      await api.post('/api/craftsmen/profile-image', fd)
      setImageMsg('تم تحديث الصورة')
    } catch (e) { setError(errorMessage(e)) }
  }

  const set = (k: string, v: string) => setForm((p) => ({ ...p, [k]: v }))

  return (
    <div className="card">
      <h3 className="mb">تعديل الملف المهني</h3>
      {error && <div className="alert alert-error">{error}</div>}
      {imageMsg && <div className="alert alert-success">{imageMsg}</div>}
      <div className="grid grid-2">
        <div className="field"><label>الاسم</label><input value={form.fullName} onChange={(e) => set('fullName', e.target.value)} /></div>
        <div className="field"><label>المهنة</label><input value={form.profession} onChange={(e) => set('profession', e.target.value)} /></div>
        <div className="field"><label>المدينة</label><input value={form.city} onChange={(e) => set('city', e.target.value)} /></div>
        <div className="field"><label>المنطقة</label><input value={form.area} onChange={(e) => set('area', e.target.value)} /></div>
        <div className="field"><label>سنوات الخبرة</label><input type="number" min={0} max={60} value={form.experienceYears} onChange={(e) => set('experienceYears', e.target.value)} /></div>
        <div className="field"><label>نطاق الخدمة (كم)</label><input type="number" min={1} max={200} value={form.serviceRadiusKm} onChange={(e) => set('serviceRadiusKm', e.target.value)} /></div>
        <div className="field"><label>الهاتف</label><input value={form.phone} onChange={(e) => set('phone', e.target.value)} /></div>
        <div className="field"><label>الصورة الشخصية</label><input type="file" accept="image/jpeg,image/png,image/webp" onChange={(e) => e.target.files?.[0] && uploadImage(e.target.files[0])} /></div>
      </div>
      <div className="field"><label>نبذة</label><textarea rows={3} value={form.description} onChange={(e) => set('description', e.target.value)} /></div>
      <div className="field"><label>المهارات</label><input value={form.skills} onChange={(e) => set('skills', e.target.value)} placeholder="مثال: تأسيس، صيانة، كشف أعطال" /></div>
      <div className="field"><label>الأقسام</label>
        <div className="chips">
          {categories.map((c) => (
            <button key={c.id} className={`tab ${cats.includes(c.id) ? 'active' : ''}`} onClick={() => setCats((p) => (p.includes(c.id) ? p.filter((x) => x !== c.id) : [...p, c.id]))}><Icon name={c.icon} size={14} style={{ verticalAlign: -2 }} /> {c.name}</button>
          ))}
        </div></div>
      <button className="btn btn-primary" onClick={save}>حفظ التعديلات</button>
    </div>
  )
}
