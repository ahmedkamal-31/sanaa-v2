import { useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth'
import { errorMessage } from '../api'

export default function Login() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    setBusy(true); setError('')
    try {
      const u = await login(email, password)
      navigate(u.role === 'Admin' ? '/admin' : u.role === 'Craftsman' ? '/dashboard/craftsman' : '/dashboard')
    } catch (err) { setError(errorMessage(err)) } finally { setBusy(false) }
  }

  return (
    <div className="container" style={{ maxWidth: 440, padding: '48px 16px' }}>
      <div className="card">
        <h2 className="section-title">تسجيل الدخول</h2>
        <p className="section-sub">أهلاً بعودتك</p>
        {error && <div className="alert alert-error">{error}</div>}
        <form onSubmit={submit}>
          <div className="field"><label>البريد الإلكتروني</label>
            <input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} /></div>
          <div className="field"><label>كلمة المرور</label>
            <input type="password" required value={password} onChange={(e) => setPassword(e.target.value)} /></div>
          <button className="btn btn-primary" style={{ width: '100%' }} disabled={busy}>{busy ? 'جارٍ الدخول…' : 'دخول'}</button>
        </form>
        <p className="hint mt" style={{ textAlign: 'center' }}>
          ليس لديك حساب؟ <Link to="/register">إنشاء حساب عميل</Link> · <Link to="/register?type=craftsman">انضم كصنايعي</Link>
        </p>
      </div>
    </div>
  )
}
