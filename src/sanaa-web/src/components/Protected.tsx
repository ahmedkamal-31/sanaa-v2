import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../auth'
import { Loading } from './bits'

export default function Protected({ children }: { children: JSX.Element }) {
  const { user, loading } = useAuth()
  const location = useLocation()
  if (loading) return <Loading />
  if (!user) return <Navigate to="/login" state={{ from: location }} replace />
  return children
}
