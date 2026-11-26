import { useEffect, useRef, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import * as signalR from '@microsoft/signalr'
import { api, errorMessage, fmtDateTime } from '../api'
import type { MessageDto, PagedResult } from '../types'
import { Loading } from '../components/bits'
import { useAuth } from '../auth'

export default function Chat() {
  const { id } = useParams()
  const convId = parseInt(id || '0')
  const { user } = useAuth()
  const navigate = useNavigate()
  const [messages, setMessages] = useState<MessageDto[]>([])
  const [text, setText] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const bottomRef = useRef<HTMLDivElement>(null)
  const hubRef = useRef<signalR.HubConnection | null>(null)

  const load = () => api.get<PagedResult<MessageDto>>(`/api/conversations/${convId}/messages`)
    .then((r) => setMessages(r.data.items))
    .catch((e) => setError(errorMessage(e)))
    .finally(() => setLoading(false))

  useEffect(() => {
    if (!user) { navigate('/login'); return }
    load()
    // SignalR realtime with REST polling fallback
    const token = localStorage.getItem('sanaa_token')
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/chat', { accessTokenFactory: () => token || '' })
      .withAutomaticReconnect()
      .build()
    conn.on('message', (m: MessageDto) => {
      setMessages((prev) => (prev.some((x) => x.id === m.id) ? prev : [...prev, { ...m, isMine: m.senderId === user.id }]))
    })
    conn.start().then(() => conn.invoke('JoinConversation', convId)).catch(() => {
      const t = setInterval(load, 4000)
      hubRef.current = null
      return () => clearInterval(t)
    })
    hubRef.current = conn
    return () => { conn.invoke('LeaveConversation', convId).catch(() => {}); conn.stop().catch(() => {}) }
  }, [convId, user, navigate])

  useEffect(() => { bottomRef.current?.scrollIntoView({ behavior: 'smooth' }) }, [messages])

  const send = async (e: React.FormEvent) => {
    e.preventDefault()
    if (!text.trim()) return
    const content = text.trim()
    setText('')
    try {
      const r = await api.post<MessageDto>(`/api/conversations/${convId}/messages`, { content })
      setMessages((prev) => (prev.some((x) => x.id === r.data.id) ? prev : [...prev, r.data]))
    } catch (err) { setError(errorMessage(err)); setText(content) }
  }

  if (loading) return <Loading />

  return (
    <div className="container" style={{ maxWidth: 640, padding: '24px 16px' }}>
      <h2 className="section-title mb">المحادثة</h2>
      {error && <div className="alert alert-error">{error}</div>}
      <div className="chat-box">
        <div className="chat-messages">
          {messages.length === 0 && <p className="hint" style={{ textAlign: 'center' }}>ابدأ المحادثة بأول رسالة</p>}
          {messages.map((m) => (
            <div key={m.id} className={`msg ${m.isMine ? 'mine' : 'theirs'}`}>
              {!m.isMine && <strong style={{ fontSize: 12.5 }}>{m.senderName}</strong>}
              <div>{m.content}</div>
              <span className="time">{fmtDateTime(m.createdAt)}</span>
            </div>
          ))}
          <div ref={bottomRef} />
        </div>
        <form className="chat-input" onSubmit={send}>
          <input className="input" placeholder="اكتب رسالتك…" value={text} onChange={(e) => setText(e.target.value)} />
          <button className="btn btn-primary" type="submit">إرسال</button>
        </form>
      </div>
    </div>
  )
}
