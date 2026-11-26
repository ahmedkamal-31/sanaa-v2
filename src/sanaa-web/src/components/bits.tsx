import { Link } from 'react-router-dom'
import type { CraftsmanListItem, CategoryDto } from '../types'
import { Icon, Stars } from './icons'

export function RatingStars({ rating, count }: { rating: number; count?: number }) {
  return (
    <span className="row" style={{ gap: 4 }}>
      <Stars rating={rating} />
      <span className="rating-text">{rating > 0 ? rating.toFixed(1) : 'جديد'}{count !== undefined && ` (${count})`}</span>
    </span>
  )
}

export const STATUS_LABELS: Record<string, string> = {
  Pending: 'في الانتظار', Accepted: 'مقبول', Rejected: 'مرفوض', Confirmed: 'مؤكد',
  InProgress: 'قيد التنفيذ', Completed: 'مكتمل', Cancelled: 'ملغي',
}

export function StatusBadge({ status }: { status: string }) {
  return <span className={`badge badge-${status}`}>{STATUS_LABELS[status] || status}</span>
}

export function Loading() {
  return <div className="loading">جارٍ التحميل…</div>
}

export function EmptyState({ icon = 'inbox', text, action }: { icon?: string; text: string; action?: React.ReactNode }) {
  return (
    <div className="empty">
      <div className="icon"><Icon name={icon} size={40} style={{ color: '#a1a1aa' }} /></div>
      <p>{text}</p>
      {action && <div className="mt">{action}</div>}
    </div>
  )
}

export function ErrorBox({ message }: { message: string }) {
  return <div className="alert alert-error">{message}</div>
}

export function Avatar({ name, url, size }: { name: string; url?: string; size?: number }) {
  const style = size ? { width: size, height: size, fontSize: size * 0.4 } : undefined
  if (url) return <img className="avatar" style={style} src={url} alt={name} />
  return <div className="avatar" style={style}>{name?.[0] || '؟'}</div>
}

export function CraftsmanCard({ c }: { c: CraftsmanListItem }) {
  return (
    <div className="card craftsman-card">
      <div className="craftsman-head">
        <Avatar name={c.fullName} url={c.profileImageUrl} />
        <div>
          <strong>{c.fullName}</strong>
          <div className="hint">{c.profession} · خبرة {c.experienceYears} سنة</div>
          {c.isDemo && <div style={{ marginTop: 4 }}><span className="chip" style={{ background: '#fef3c7', color: '#92400e', fontSize: 11 }}>حساب تجريبي</span></div>}
        </div>
      </div>
      <RatingStars rating={c.averageRating} count={c.reviewCount} />
      {c.description && <p className="hint">{c.description}</p>}
      <div className="chips">
        {c.categories.map((cat) => <span key={cat} className="chip">{cat}</span>)}
        <span className="chip chip-gray" style={{ display: 'inline-flex', alignItems: 'center', gap: 3 }}><Icon name="pin" size={13} /> {c.city} - {c.area}</span>
        {c.distanceKm !== undefined && c.distanceKm !== null && <span className="chip chip-gray">يبعد {c.distanceKm} كم</span>}
      </div>
      <div className="row between">
        <span className={`available-dot ${c.isAvailableToday ? '' : 'unavailable'}`}>
          {c.isAvailableToday ? 'متاح اليوم' : 'غير متاح اليوم'}
        </span>
        <Link className="btn btn-outline btn-sm" to={`/craftsmen/${c.id}`}>عرض الملف</Link>
      </div>
    </div>
  )
}

export function CategoryCard({ cat, onClick }: { cat: CategoryDto; onClick?: () => void }) {
  return (
    <div className="card cat-card" onClick={onClick}>
      <div className="icon"><Icon name={cat.icon} size={34} /></div>
      <h3>{cat.name}</h3>
      <div className="count">{cat.craftsmenCount > 0 ? `${cat.craftsmenCount} صنايعي متاح` : 'قريباً'}</div>
    </div>
  )
}

export function Pagination({ page, totalPages, onPage }: { page: number; totalPages: number; onPage: (p: number) => void }) {
  if (totalPages <= 1) return null
  return (
    <div className="pagination">
      <button className="btn btn-ghost btn-sm" disabled={page <= 1} onClick={() => onPage(page - 1)}>السابق</button>
      <span className="hint" style={{ alignSelf: 'center' }}>صفحة {page} من {totalPages}</span>
      <button className="btn btn-ghost btn-sm" disabled={page >= totalPages} onClick={() => onPage(page + 1)}>التالي</button>
    </div>
  )
}

export function ConfirmModal({ title, body, confirmText = 'تأكيد', onConfirm, onClose, danger }: {
  title: string; body: string; confirmText?: string; onConfirm: () => void; onClose: () => void; danger?: boolean
}) {
  return (
    <div className="modal-back" onClick={onClose}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h3 className="mb">{title}</h3>
        <p className="hint mb">{body}</p>
        <div className="row" style={{ justifyContent: 'flex-end' }}>
          <button className="btn btn-ghost" onClick={onClose}>إلغاء</button>
          <button className={`btn ${danger ? 'btn-danger' : 'btn-primary'}`} onClick={onConfirm}>{confirmText}</button>
        </div>
      </div>
    </div>
  )
}
