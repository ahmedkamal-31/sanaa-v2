import axios, { AxiosError } from 'axios'

export const api = axios.create({ baseURL: '/' })

api.interceptors.request.use((config) => {
  const token = localStorage.getItem('sanaa_token')
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

export function errorMessage(err: unknown): string {
  const e = err as AxiosError<{ error?: { message?: string } }>
  return e?.response?.data?.error?.message || 'حدث خطأ، حاول مرة أخرى'
}

export function fmtDate(d?: string): string {
  if (!d) return ''
  try {
    return new Date(d).toLocaleDateString('ar-EG', { year: 'numeric', month: 'long', day: 'numeric' })
  } catch { return d }
}

export function fmtDateTime(d?: string): string {
  if (!d) return ''
  try {
    return new Date(d).toLocaleString('ar-EG', { month: 'short', day: 'numeric', hour: '2-digit', minute: '2-digit' })
  } catch { return d }
}

export const DAY_NAMES = ['الأحد', 'الاثنين', 'الثلاثاء', 'الأربعاء', 'الخميس', 'الجمعة', 'السبت']
