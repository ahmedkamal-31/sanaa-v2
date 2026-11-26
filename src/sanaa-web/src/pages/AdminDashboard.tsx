import { Icon } from '../components/icons'
import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api, errorMessage, fmtDate } from '../api'
import type { AdminDashboard, AdminCraftsmanRow, AdminUserRow, PagedResult, CategoryDto, ReportDto } from '../types'
import { Loading, StatusBadge } from '../components/bits'
import { useAuth } from '../auth'

export default function AdminDashboardPage() {
  const { user } = useAuth()
  const navigate = useNavigate()
  const [tab, setTab] = useState('overview')
  const [dash, setDash] = useState<AdminDashboard | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [msg, setMsg] = useState('')

  useEffect(() => {
    if (!user) { navigate('/login'); return }
    if (user.role !== 'Admin') { navigate('/dashboard'); return }
    api.get<AdminDashboard>('/api/admin/dashboard')
      .then((r) => setDash(r.data))
      .catch((e) => setError(errorMessage(e)))
      .finally(() => setLoading(false))
  }, [user, navigate])

  if (!user || user.role !== 'Admin') return null
  if (loading) return <Loading />

  return (
    <div className="container" style={{ padding: '32px 16px' }}>
      <h2 className="section-title mb">لوحة تحكم الإدارة</h2>
      {error && <div className="alert alert-error">{error}</div>}
      {msg && <div className="alert alert-success">{msg}</div>}

      {dash && (
        <div className="grid grid-4 mb">
          <div className="card stat"><div className="num">{dash.totalUsers}</div><div className="lbl">المستخدمون</div></div>
          <div className="card stat"><div className="num">{dash.totalCraftsmen}</div><div className="lbl">الصنايعية ({dash.pendingCraftsmen} بانتظار الاعتماد)</div></div>
          <div className="card stat"><div className="num">{dash.totalBookings}</div><div className="lbl">الحجوزات ({dash.pendingBookings} منتظرة)</div></div>
          <div className="card stat"><div className="num">{dash.completedBookings}</div><div className="lbl">أعمال مكتملة</div></div>
        </div>
      )}

      <div className="tabs">
        {[['overview', 'نظرة عامة'], ['craftsmen', 'اعتماد الصنايعية'], ['users', 'المستخدمون'], ['reports', 'البلاغات'], ['categories', 'الأقسام']].map(([k, l]) => (
          <button key={k} className={`tab ${tab === k ? 'active' : ''}`} onClick={() => setTab(k)}>{l}</button>
        ))}
      </div>

      {tab === 'overview' && dash && (
        <div className="grid grid-2">
          <div className="card">
            <h3 className="mb">أحدث الحجوزات</h3>
            <div className="table-wrap"><table>
              <thead><tr><th>#</th><th>العميل</th><th>الصنايعي</th><th>الحالة</th><th>التاريخ</th></tr></thead>
              <tbody>{dash.recentBookings.map((b) => (
                <tr key={b.id}><td>{b.id}</td><td>{b.customerName}</td><td>{b.craftsmanName}</td><td><StatusBadge status={b.status} /></td><td>{fmtDate(b.createdAt)}</td></tr>
              ))}</tbody>
            </table></div>
          </div>
          <div className="card">
            <h3 className="mb">أحدث المسجلين</h3>
            <div className="table-wrap"><table>
              <thead><tr><th>الاسم</th><th>الدور</th><th>التاريخ</th></tr></thead>
              <tbody>{dash.recentUsers.map((u) => (
                <tr key={u.id}><td>{u.fullName}</td><td>{{ Admin: 'إدارة', Customer: 'عميل', Craftsman: 'صنايعي' }[u.role] || u.role}</td><td>{fmtDate(u.createdAt)}</td></tr>
              ))}</tbody>
            </table></div>
          </div>
        </div>
      )}

      {tab === 'craftsmen' && <CraftsmenApproval onAction={(m) => setMsg(m)} />}
      {tab === 'users' && <UsersManager onAction={(m) => setMsg(m)} />}
      {tab === 'reports' && <ReportsManager onAction={(m) => setMsg(m)} />}
      {tab === 'categories' && <CategoriesManager onAction={(m) => setMsg(m)} />}
    </div>
  )
}

function CraftsmenApproval({ onAction }: { onAction: (m: string) => void }) {
  const [data, setData] = useState<PagedResult<AdminCraftsmanRow> | null>(null)
  const [filter, setFilter] = useState('Pending')
  const [error, setError] = useState('')

  const load = () => api.get<PagedResult<AdminCraftsmanRow>>(`/api/admin/craftsmen?status=${filter}&pageSize=50`)
    .then((r) => setData(r.data)).catch((e) => setError(errorMessage(e)))
  useEffect(() => { load() }, [filter])

  const act = async (id: number, action: 'approve' | 'reject') => {
    try {
      const reason = action === 'reject' ? prompt('سبب الرفض (اختياري):') ?? '' : undefined
      await api.put(`/api/admin/craftsmen/${id}/${action}`, reason !== undefined ? { reason } : {})
      onAction(action === 'approve' ? 'تم اعتماد الحرفي' : 'تم رفض الحرفي')
      load()
    } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="card">
      <div className="tabs">
        {[['Pending', 'بانتظار الاعتماد'], ['Approved', 'معتمدون'], ['Rejected', 'مرفوضون']].map(([k, l]) => (
          <button key={k} className={`tab ${filter === k ? 'active' : ''}`} onClick={() => setFilter(k)}>{l}</button>
        ))}
      </div>
      {error && <div className="alert alert-error">{error}</div>}
      {!data ? <Loading /> : data.items.length === 0 ? <p className="hint">لا توجد حسابات هنا</p> : (
        <div className="table-wrap"><table>
          <thead><tr><th>الاسم</th><th>المهنة</th><th>المدينة</th><th>الخبرة</th><th>التقييم</th><th>التسجيل</th><th></th></tr></thead>
          <tbody>{data.items.map((c) => (
            <tr key={c.id}>
              <td>{c.name}<div className="hint">{c.email}</div></td>
              <td>{c.profession}</td><td>{c.city} - {c.area}</td><td>{c.experienceYears} سنة</td>
              <td>{c.averageRating > 0 ? `${c.averageRating} (${c.reviewCount})` : '—'}</td>
              <td>{fmtDate(c.createdAt)}</td>
              <td className="row">
                {c.approvalStatus !== 'Approved' && <button className="btn btn-primary btn-sm" onClick={() => act(c.id, 'approve')}>اعتماد</button>}
                {c.approvalStatus !== 'Rejected' && <button className="btn btn-danger btn-sm" onClick={() => act(c.id, 'reject')}>رفض</button>}
              </td>
            </tr>
          ))}</tbody>
        </table></div>
      )}
    </div>
  )
}

function UsersManager({ onAction }: { onAction: (m: string) => void }) {
  const [data, setData] = useState<PagedResult<AdminUserRow> | null>(null)
  const [q, setQ] = useState('')
  const [error, setError] = useState('')

  const load = () => api.get<PagedResult<AdminUserRow>>(`/api/admin/users?q=${encodeURIComponent(q)}&pageSize=50`)
    .then((r) => setData(r.data)).catch((e) => setError(errorMessage(e)))
  useEffect(() => { load() }, [])

  const toggle = async (u: AdminUserRow) => {
    try {
      await api.put(`/api/admin/users/${u.id}/${u.isActive ? 'suspend' : 'activate'}`)
      onAction(u.isActive ? 'تم إيقاف الحساب' : 'تم تفعيل الحساب')
      load()
    } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="card">
      <div className="row mb">
        <input className="input" style={{ maxWidth: 280 }} placeholder="ابحث بالاسم أو البريد…" value={q} onChange={(e) => setQ(e.target.value)} onKeyDown={(e) => e.key === 'Enter' && load()} />
        <button className="btn btn-outline" onClick={load}>بحث</button>
      </div>
      {error && <div className="alert alert-error">{error}</div>}
      {!data ? <Loading /> : (
        <div className="table-wrap"><table>
          <thead><tr><th>الاسم</th><th>البريد</th><th>الدور</th><th>الحالة</th><th>التسجيل</th><th></th></tr></thead>
          <tbody>{data.items.map((u) => (
            <tr key={u.id}>
              <td>{u.fullName}</td><td>{u.email}</td>
              <td>{{ Admin: 'إدارة', Customer: 'عميل', Craftsman: 'صنايعي' }[u.role] || u.role}{u.approvalStatus ? ` (${u.approvalStatus})` : ''}</td>
              <td>{u.isActive ? <span className="badge badge-Completed">نشط</span> : <span className="badge badge-Cancelled">موقوف</span>}</td>
              <td>{fmtDate(u.createdAt)}</td>
              <td>{u.role !== 'Admin' && <button className={`btn btn-sm ${u.isActive ? 'btn-danger' : 'btn-primary'}`} onClick={() => toggle(u)}>{u.isActive ? 'إيقاف' : 'تفعيل'}</button>}</td>
            </tr>
          ))}</tbody>
        </table></div>
      )}
    </div>
  )
}

function ReportsManager({ onAction }: { onAction: (m: string) => void }) {
  const [data, setData] = useState<PagedResult<ReportDto> | null>(null)
  const [filter, setFilter] = useState('Open')
  const [error, setError] = useState('')

  const load = () => api.get<PagedResult<ReportDto>>(`/api/admin/reports?status=${filter}&pageSize=50`)
    .then((r) => setData(r.data)).catch((e) => setError(errorMessage(e)))
  useEffect(() => { load() }, [filter])

  const act = async (r: ReportDto, action: 'resolve' | 'dismiss') => {
    try {
      await api.put(`/api/admin/reports/${r.id}/${action}`, { note: null })
      onAction(action === 'resolve' ? 'تمت معالجة البلاغ' : 'تم تجاهل البلاغ')
      load()
    } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="card">
      <div className="tabs">
        {[['Open', 'مفتوحة'], ['Resolved', 'تمت معالجتها'], ['Dismissed', 'متجاهلة']].map(([k, l]) => (
          <button key={k} className={`tab ${filter === k ? 'active' : ''}`} onClick={() => setFilter(k)}>{l}</button>
        ))}
      </div>
      {error && <div className="alert alert-error">{error}</div>}
      {!data ? <Loading /> : data.items.length === 0 ? <p className="hint">لا توجد بلاغات</p> : (
        <div className="table-wrap"><table>
          <thead><tr><th>الهدف</th><th>المبلِّغ</th><th>السبب</th><th>التاريخ</th><th>الحالة</th><th></th></tr></thead>
          <tbody>{data.items.map((r) => (
            <tr key={r.id}>
              <td>{r.targetType === 'Craftsman' ? `صنايعي: ${r.craftsmanName}` : `تقييم${r.reviewExcerpt ? `: ${r.reviewExcerpt}` : ''}`}</td>
              <td>{r.reporterName}</td>
              <td style={{ maxWidth: 260 }}>{r.reason}</td>
              <td>{fmtDate(r.createdAt)}</td>
              <td><span className={`badge badge-${r.status === 'Open' ? 'Pending' : r.status === 'Resolved' ? 'Completed' : 'Cancelled'}`}>{r.status === 'Open' ? 'مفتوح' : r.status === 'Resolved' ? 'تمت المعالجة' : 'متجاهل'}</span></td>
              <td>{r.status === 'Open' && (
                <span className="row" style={{ gap: 6 }}>
                  <button className="btn btn-sm btn-primary" onClick={() => act(r, 'resolve')}>معالجة</button>
                  <button className="btn btn-sm" onClick={() => act(r, 'dismiss')}>تجاهل</button>
                </span>
              )}</td>
            </tr>
          ))}</tbody>
        </table></div>
      )}
    </div>
  )
}

function CategoriesManager({ onAction }: { onAction: (m: string) => void }) {
  const [cats, setCats] = useState<CategoryDto[]>([])
  const [name, setName] = useState('')
  const [icon, setIcon] = useState('maintenance')
  const [description, setDescription] = useState('')
  const [error, setError] = useState('')

  const load = () => api.get<CategoryDto[]>('/api/categories').then((r) => setCats(r.data)).catch((e) => setError(errorMessage(e)))
  useEffect(() => { load() }, [])

  const add = async () => {
    if (!name.trim()) return
    try {
      await api.post('/api/categories', { name: name.trim(), description, icon })
      setName(''); setDescription('')
      onAction('تمت إضافة القسم'); load()
    } catch (e) { setError(errorMessage(e)) }
  }

  return (
    <div className="card">
      <h3 className="mb">أقسام الخدمات</h3>
      {error && <div className="alert alert-error">{error}</div>}
      <div className="row mb">
        <input className="input" style={{ maxWidth: 80 }} value={icon} onChange={(e) => setIcon(e.target.value)} title="اسم الأيقونة (electrical, plumbing, carpentry, painting, cooling, appliances, maintenance)" />
        <input className="input" style={{ maxWidth: 200 }} placeholder="اسم القسم" value={name} onChange={(e) => setName(e.target.value)} />
        <input className="input" placeholder="وصف مختصر" value={description} onChange={(e) => setDescription(e.target.value)} />
        <button className="btn btn-primary" onClick={add}>إضافة</button>
      </div>
      <div className="chips">
        {cats.map((c) => <span key={c.id} className="chip"><Icon name={c.icon} size={14} style={{ verticalAlign: -2 }} /> {c.name} ({c.craftsmenCount})</span>)}
      </div>
    </div>
  )
}
