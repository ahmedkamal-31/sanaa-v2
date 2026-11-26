import { useState } from 'react'
import { api, errorMessage } from '../api'

export function ReportModal({ target, onClose }: { target: { targetType: string; craftsmanProfileId?: number; reviewId?: number; label: string }; onClose: (sent: boolean) => void }) {
  const [reason, setReason] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  const submit = async () => {
    if (reason.trim().length < 3) { setError('اكتب سبب البلاغ (٣ أحرف على الأقل)'); return }
    setBusy(true); setError('')
    try {
      await api.post('/api/reports', {
        targetType: target.targetType,
        craftsmanProfileId: target.craftsmanProfileId ?? null,
        reviewId: target.reviewId ?? null,
        reason: reason.trim(),
      })
      onClose(true)
    } catch (e) {
      setError(errorMessage(e))
      setBusy(false)
    }
  }

  return (
    <div className="modal-back" onClick={() => onClose(false)}>
      <div className="modal" onClick={(e) => e.stopPropagation()}>
        <h3 className="mb">إبلاغ عن {target.label}</h3>
        <p className="hint mb">سيراجع فريق الإدارة بلاغك ويتخذ الإجراء المناسب.</p>
        {error && <div className="alert alert-error">{error}</div>}
        <textarea className="input" rows={4} maxLength={500} placeholder="سبب البلاغ..." value={reason} onChange={(e) => setReason(e.target.value)} />
        <div className="row mt" style={{ gap: 10, justifyContent: 'flex-end' }}>
          <button className="btn" onClick={() => onClose(false)} disabled={busy}>إلغاء</button>
          <button className="btn btn-primary" onClick={submit} disabled={busy}>{busy ? 'جارٍ الإرسال...' : 'إرسال البلاغ'}</button>
        </div>
      </div>
    </div>
  )
}
