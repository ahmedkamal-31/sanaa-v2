import { useEffect, useState } from 'react'
import { Link, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth'
import { api } from '../api'
import { Icon } from './icons'

export default function Layout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const [unread, setUnread] = useState(0)
  const [menuOpen, setMenuOpen] = useState(false)

  useEffect(() => {
    if (!user) return
    const load = () => api.get('/api/notifications?pageSize=1').then((r) => setUnread(r.data.unreadCount)).catch(() => {})
    load()
    const t = setInterval(load, 30000)
    return () => clearInterval(t)
  }, [user])

  const dashPath = user?.role === 'Admin' ? '/admin' : user?.role === 'Craftsman' ? '/dashboard/craftsman' : '/dashboard'

  return (
    <>
      <nav className="navbar">
        <div className="container">
          <Link to="/" className="logo" onClick={() => setMenuOpen(false)}>صنعة<span>.</span></Link>
          <Link to="/search" className="nav-search-link">ابحث عن صنايعي</Link>
          <div className="nav-links">
            {user ? (
              <>
                <button className="bell" onClick={() => navigate('/notifications')} title="الإشعارات">
                  <Icon name="bell" size={20} />{unread > 0 && <span className="count">{unread}</span>}
                </button>
                <Link to="/messages" style={{ display: 'inline-flex', alignItems: 'center', gap: 4 }}><Icon name="chat" size={15} /> الرسائل</Link>
                <Link to={dashPath}>لوحة التحكم</Link>
                <span className="hint">أهلاً، {user.fullName.split(' ')[0]}</span>
                <button className="btn btn-ghost btn-sm" onClick={() => { logout(); navigate('/') }}>خروج</button>
              </>
            ) : (
              <>
                <Link to="/login">تسجيل الدخول</Link>
                <Link to="/register" className="btn btn-primary btn-sm">إنشاء حساب</Link>
                <Link to="/register?type=craftsman" className="btn btn-outline btn-sm">انضم كصنايعي</Link>
              </>
            )}
          </div>
          <button className="menu-btn" aria-label="القائمة" aria-expanded={menuOpen} onClick={() => setMenuOpen((v) => !v)}>
            <svg width="24" height="24" viewBox="0 0 24 24" fill="currentColor"><path d="M3 6h18v2H3V6zm0 5h18v2H3v-2zm0 5h18v2H3v-2z"/></svg>
          </button>
        </div>
        {menuOpen && (
          <div className="mobile-menu" onClick={() => setMenuOpen(false)}>
            <Link to="/search">ابحث عن صنايعي</Link>
            {user ? (
              <>
                <Link to="/notifications">الإشعارات{unread > 0 ? ` (${unread})` : ''}</Link>
                <Link to="/messages">الرسائل</Link>
                <Link to={dashPath}>لوحة التحكم</Link>
                <button className="btn btn-ghost btn-sm" onClick={() => { logout(); navigate('/') }}>تسجيل الخروج</button>
              </>
            ) : (
              <>
                <Link to="/login">تسجيل الدخول</Link>
                <Link to="/register" className="btn btn-primary btn-sm">إنشاء حساب</Link>
                <Link to="/register?type=craftsman" className="btn btn-outline btn-sm">انضم كصنايعي</Link>
              </>
            )}
          </div>
        )}
      </nav>
      {user?.isDemo && (
        <div style={{ background: '#fef3c7', color: '#92400e', textAlign: 'center', padding: '6px 12px', fontSize: 13 }}>
          أنت تستخدم حساباً تجريبياً — كل البيانات المعروضة (الصنايعية والتقييمات والحجوزات) بيانات تجريبية لأغراض العرض فقط
        </div>
      )}
      <main style={{ minHeight: '70vh' }}>
        <Outlet />
      </main>
      <footer className="footer">
        <div className="container">
          <div>
            <div className="logo" style={{ color: '#fff' }}>صنعة<span>.</span></div>
            <p>منصة تربطك بأمهر الصنايعية في منطقتك</p>
            <p style={{ fontSize: 12, opacity: 0.7 }}>نسخة تجريبية — الحسابات والتقييمات الموسومة «تجريبي» ليست عملاء حقيقيين</p>
          </div>
          <div className="row" style={{ gap: 20 }}>
            <Link to="/search">البحث</Link>
            <Link to="/register?type=craftsman">انضم كصنايعي</Link>
            <Link to="/login">تسجيل الدخول</Link>
          </div>
        </div>
      </footer>
    </>
  )
}
