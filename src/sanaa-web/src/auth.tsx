import { createContext, useContext, useEffect, useState, ReactNode } from 'react'
import { api } from './api'
import type { UserDto } from './types'

interface AuthContextType {
  user: UserDto | null
  loading: boolean
  login: (email: string, password: string) => Promise<UserDto>
  registerCustomer: (data: Record<string, unknown>) => Promise<UserDto>
  registerCraftsman: (data: Record<string, unknown>) => Promise<UserDto>
  logout: () => void
  refresh: () => Promise<void>
}

const AuthContext = createContext<AuthContextType>(null as unknown as AuthContextType)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserDto | null>(null)
  const [loading, setLoading] = useState(true)

  useEffect(() => {
    const token = localStorage.getItem('sanaa_token')
    if (!token) { setLoading(false); return }
    api.get<UserDto>('/api/auth/me')
      .then((r) => setUser(r.data))
      .catch(() => localStorage.removeItem('sanaa_token'))
      .finally(() => setLoading(false))
  }, [])

  const saveAuth = (token: string, u: UserDto) => {
    localStorage.setItem('sanaa_token', token)
    setUser(u)
    return u
  }

  const login = async (email: string, password: string) => {
    const r = await api.post('/api/auth/login', { email, password })
    return saveAuth(r.data.token, r.data.user)
  }
  const registerCustomer = async (data: Record<string, unknown>) => {
    const r = await api.post('/api/auth/register', data)
    return saveAuth(r.data.token, r.data.user)
  }
  const registerCraftsman = async (data: Record<string, unknown>) => {
    const r = await api.post('/api/auth/register-craftsman', data)
    return saveAuth(r.data.token, r.data.user)
  }
  const logout = () => {
    localStorage.removeItem('sanaa_token')
    setUser(null)
  }
  const refresh = async () => {
    const r = await api.get<UserDto>('/api/auth/me')
    setUser(r.data)
  }

  return <AuthContext.Provider value={{ user, loading, login, registerCustomer, registerCraftsman, logout, refresh }}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)
