import { Icon } from '../components/icons'
import { useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth'
import { api, errorMessage } from '../api'
import type { CategoryDto } from '../types'

export default function Register() {
  const [params] = useSearchParams()
  const [type, setType] = useState<'customer' | 'craftsman'>(params.get('type') === 'craftsman' ? 'craftsman' : 'customer')
  const { registerCustomer, registerCraftsman } = useAuth()
  const navigate = useNavigate()
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [form, setForm] = useState({ fullName: '', email: '', password: '', phone: '', profession: '', city: '', area: '', experienceYears: '1', description: '' })
  const [selectedCats, setSelectedCats] = useState<number[]>([])
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (type === 'craftsman') api.get<CategoryDto[]>('/api/categories').then((r) => setCategories(r.data)).catch(() => {})
  }, [type])

  const set = (k: string, v: string) => setForm((f) => ({ ...f, [k]: v }))
  const toggleCat = (id: number) =>
    setSelectedCats((prev) => (prev.includes(id) ? prev.filter((x) => x !== id) : [...prev, id]))

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    setBusy(true); setError('')
    try {
      if (type === 'customer') {
        await registerCustomer({ fullName: form.fullName, email: form.email, password: form.password, phone: form.phone })
        navigate('/dashboard')
      } else {
        if (selectedCats.length === 0) { setError('اختر تصنيف خدمة واحداً على الأقل'); setBusy(false); return }
        await registerCraftsman({
          fullName: form.fullName, email: form.email, password: form.password, phone: form.phone,
          profession: form.profession, categoryIds: selectedCats, city: form.city, area: form.area,
          experienceYears: parseInt(form.experienceYears) || 0, description: form.description,
        })
        navigate('/dashboard/craftsman')
      }
    } catch (err) { setError(errorMessage(err)) } finally { setBusy(false) }
  }

  return (
    <div className="container" style={{ maxWidth: 520, padding: '40px 16px' }}>
      <div className="card">
        <div className="tabs">
          <button className={`tab ${type === 'customer' ? 'active' : ''}`} onClick={() => setType('customer')}>حساب عميل</button>
          <button className={`tab ${type === 'craftsman' ? 'active' : ''}`} onClick={() => setType('craftsman')}>حساب صنايعي</button>
        </div>
        <h2 className="section-title">{type === 'customer' ? 'إنشاء حساب عميل' : 'انضم كصنايعي'}</h2>
        <p className="section-sub">{type === 'craftsman' ? 'سيتم مراجعة حسابك من الإدارة قبل ظهورك في نتائج البحث' : 'احجز خدمات من أمهر الصنايعية'}</p>
        {error && <div className="alert alert-error">{error}</div>}
        <form onSubmit={submit}>
          <div className="field"><label>الاسم الكامل</label>
            <input required minLength={2} value={form.fullName} onChange={(e) => set('fullName', e.target.value)} /></div>
          <div className="field"><label>البريد الإلكتروني</label>
            <input type="email" required value={form.email} onChange={(e) => set('email', e.target.value)} /></div>
          <div className="field"><label>كلمة المرور</label>
            <input type="password" required minLength={6} value={form.password} onChange={(e) => set('password', e.target.value)} />
            <div className="hint">٦ أحرف على الأقل</div></div>
          <div className="field"><label>رقم الهاتف</label>
            <input required minLength={6} value={form.phone} onChange={(e) => set('phone', e.target.value)} /></div>
          {type === 'craftsman' && (
            <>
              <div className="field"><label>المهنة الرئيسية</label>
                <input required placeholder="مثال: كهربائي" value={form.profession} onChange={(e) => set('profession', e.target.value)} /></div>
              <div className="field"><label>أقسام الخدمات</label>
                <div className="chips">
                  {categories.map((c) => (
                    <button type="button" key={c.id} className={`tab ${selectedCats.includes(c.id) ? 'active' : ''}`} onClick={() => toggleCat(c.id)}>
                      <Icon name={c.icon} size={14} style={{ verticalAlign: -2 }} /> {c.name}
                    </button>
                  ))}
                </div></div>
              <div className="grid grid-2">
                <div className="field"><label>المدينة</label>
                  <input required value={form.city} onChange={(e) => set('city', e.target.value)} /></div>
                <div className="field"><label>المنطقة</label>
                  <input required value={form.area} onChange={(e) => set('area', e.target.value)} /></div>
              </div>
              <div className="field"><label>سنوات الخبرة</label>
                <input type="number" min={0} max={60} value={form.experienceYears} onChange={(e) => set('experienceYears', e.target.value)} /></div>
              <div className="field"><label>نبذة عن شغلك</label>
                <textarea rows={3} value={form.description} onChange={(e) => set('description', e.target.value)} /></div>
            </>
          )}
          <button className="btn btn-primary" style={{ width: '100%' }} disabled={busy}>{busy ? 'جارٍ الإنشاء…' : 'إنشاء الحساب'}</button>
        </form>
        <p className="hint mt" style={{ textAlign: 'center' }}>لديك حساب بالفعل؟ <Link to="/login">تسجيل الدخول</Link></p>
      </div>
    </div>
  )
}
