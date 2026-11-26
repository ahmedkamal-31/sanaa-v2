import { Icon } from '../components/icons'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api, errorMessage } from '../api'
import type { CategoryDto, CraftsmanListItem, PagedResult } from '../types'
import { CraftsmanCard, EmptyState, Loading, Pagination } from '../components/bits'

export default function Search() {
  const [params, setParams] = useSearchParams()
  const [categories, setCategories] = useState<CategoryDto[]>([])
  const [data, setData] = useState<PagedResult<CraftsmanListItem> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [q, setQ] = useState(params.get('q') || '')
  const [city, setCity] = useState(params.get('city') || '')
  const page = parseInt(params.get('page') || '1')

  useEffect(() => { api.get<CategoryDto[]>('/api/categories').then((r) => setCategories(r.data)).catch(() => {}) }, [])

  useEffect(() => {
    setLoading(true); setError('')
    api.get<PagedResult<CraftsmanListItem>>(`/api/craftsmen?${params.toString()}`)
      .then((r) => setData(r.data))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }, [params])

  const update = (patch: Record<string, string>) => {
    const next = new URLSearchParams(params)
    Object.entries(patch).forEach(([k, v]) => { if (v) next.set(k, v); else next.delete(k) })
    next.delete('page')
    setParams(next)
  }

  const useMyLocation = () => {
    if (!navigator.geolocation) return
    navigator.geolocation.getCurrentPosition(
      (pos) => update({ lat: pos.coords.latitude.toString(), lng: pos.coords.longitude.toString(), sort: 'distance' }),
      () => alert('تعذر الوصول للموقع — يمكنك البحث بالمدينة بدلاً من ذلك'))
  }

  return (
    <div className="container" style={{ padding: '32px 16px' }}>
      <h2 className="section-title">اكتشف الصنايعية</h2>
      <div className="card mb" style={{ padding: 14 }}>
        <div className="row">
          <input className="input" style={{ flex: 2, minWidth: 140 }} placeholder="ابحث بالاسم أو الخدمة…" value={q}
            onChange={(e) => setQ(e.target.value)} onKeyDown={(e) => e.key === 'Enter' && update({ q })} />
          <input className="input" style={{ flex: 1, minWidth: 110 }} placeholder="المدينة" value={city}
            onChange={(e) => setCity(e.target.value)} onKeyDown={(e) => e.key === 'Enter' && update({ city })} />
          <select className="input" style={{ flex: 1, minWidth: 120 }} value={params.get('categoryId') || ''} onChange={(e) => update({ categoryId: e.target.value })}>
            <option value="">كل الأقسام</option>
            {categories.map((c) => <option key={c.id} value={c.id}><Icon name={c.icon} size={14} style={{ verticalAlign: -2 }} /> {c.name}</option>)}
          </select>
          <select className="input" style={{ flex: 1, minWidth: 120 }} value={params.get('minRating') || ''} onChange={(e) => update({ minRating: e.target.value })}>
            <option value="">أي تقييم</option>
            <option value="4">٤ نجوم فأكثر</option>
            <option value="3">٣ نجوم فأكثر</option>
          </select>
          <select className="input" style={{ flex: 1, minWidth: 120 }} value={params.get('sort') || ''} onChange={(e) => update({ sort: e.target.value })}>
            <option value="">الأعلى تقييماً</option>
            <option value="experience">الأكثر خبرة</option>
            <option value="distance">الأقرب مسافة</option>
          </select>
          <button className="btn btn-primary" onClick={() => update({ q, city })}>بحث</button>
          <button className="btn btn-outline" onClick={useMyLocation} title="البحث بالقرب من موقعي">قريب مني</button>
        </div>
      </div>

      {loading ? <Loading /> : error ? <div className="alert alert-error">{error}</div> :
        !data || data.items.length === 0 ? (
          <EmptyState icon="search" text="لا توجد نتائج مطابقة — جرّب تعديل البحث أو الفلاتر" />
        ) : (
          <>
            <p className="hint mb">{data.totalCount} صنايعي</p>
            <div className="grid grid-3">
              {data.items.map((c) => <CraftsmanCard key={c.id} c={c} />)}
            </div>
            <Pagination page={data.page} totalPages={data.totalPages} onPage={(p) => update({ page: String(p) })} />
          </>
        )}
    </div>
  )
}
