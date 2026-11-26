import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { api, errorMessage } from '../api'
import type { CategoryDto, CraftsmanListItem, PagedResult } from '../types'
import { CategoryCard, CraftsmanCard, Loading } from '../components/bits'

export default function Home() {
  const navigate = useNavigate()
  const [q, setQ] = useState('')
  const [city, setCity] = useState('')
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [top, setTop] = useState<CraftsmanListItem[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    Promise.all([
      api.get<CategoryDto[]>('/api/categories'),
      api.get<PagedResult<CraftsmanListItem>>('/api/craftsmen?sort=rating&pageSize=4'),
    ])
      .then(([cats, top]) => { setCategories(cats.data); setTop(top.data.items) })
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }, [])

  const search = (e: React.FormEvent) => {
    e.preventDefault()
    const params = new URLSearchParams()
    if (q.trim()) params.set('q', q.trim())
    if (city.trim()) params.set('city', city.trim())
    navigate(`/search?${params.toString()}`)
  }

  return (
    <>
      <section className="hero">
        <div className="container">
          <h1>صنايعي محترف، قريب منك، ومتقيم من ناس حقيقية</h1>
          <p>صنعة بتوصلك بأمهر الكهربائيين والسباكين والنجارين والفنيين في منطقتك — احجز بسهولة وتابع شغلك خطوة بخطوة.</p>
          <form className="hero-search" onSubmit={search}>
            <input placeholder="إيه الخدمة اللي محتاجها؟ (مثال: كهربائي)" value={q} onChange={(e) => setQ(e.target.value)} />
            <input placeholder="المدينة (مثال: أسيوط)" value={city} onChange={(e) => setCity(e.target.value)} />
            <button className="btn btn-primary" type="submit">ابحث</button>
          </form>
        </div>
      </section>

      <section className="section">
        <div className="container">
          <h2 className="section-title">أقسام الخدمات</h2>
          <p className="section-sub">اختر القسم المناسب وشوف الصنايعية المتاحين</p>
          {loading ? <Loading /> : error ? <p className="hint">{error}</p> : (
            <div className="grid grid-4">
              {categories.map((c) => (
                <CategoryCard key={c.id} cat={c} onClick={() => navigate(`/search?categoryId=${c.id}`)} />
              ))}
            </div>
          )}
        </div>
      </section>

      {top.length > 0 && (
        <section className="section" style={{ paddingTop: 0 }}>
          <div className="container">
            <h2 className="section-title">الأعلى تقييماً</h2>
            <p className="section-sub">صنايعية حصلوا على أفضل تقييمات من عملاء حقيقيين</p>
            <div className="grid grid-4">
              {top.map((c) => <CraftsmanCard key={c.id} c={c} />)}
            </div>
          </div>
        </section>
      )}

      <section className="section" style={{ background: '#fff' }}>
        <div className="container">
          <h2 className="section-title">إزاي صنعة شغالة؟</h2>
          <p className="section-sub">ثلاث خطوات وتخلص شغلك</p>
          <div className="grid grid-3 steps">
            <div className="step"><div className="n">١</div><h3>ابحث وقارن</h3><p className="hint">دور على الخدمة، قارن التقييمات والأسعار والخبرة</p></div>
            <div className="step"><div className="n">٢</div><h3>احجز موعدك</h3><p className="hint">اختر اليوم والساعة المناسبة وابعت تفاصيل الشغل</p></div>
            <div className="step"><div className="n">٣</div><h3>تابع وقيّم</h3><p className="hint">تواصل مع الصنايعي، تابع الحالة، وقيّم بعد الانتهاء</p></div>
          </div>
        </div>
      </section>

      <section className="section">
        <div className="container">
          <div className="card row between" style={{ padding: 32 }}>
            <div>
              <h2 className="section-title">إنت صنايعي شاطر؟</h2>
              <p className="section-sub" style={{ marginBottom: 0 }}>سجّل في صنعة وخلي العملاء يلاقوك — ملفك وتقييماتك هما اللي بيجيبولك شغل.</p>
            </div>
            <Link to="/register?type=craftsman" className="btn btn-primary">انضم كصنايعي</Link>
          </div>
        </div>
      </section>
    </>
  )
}
