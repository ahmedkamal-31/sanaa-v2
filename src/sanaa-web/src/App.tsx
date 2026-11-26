import { Navigate, Route, Routes } from 'react-router-dom'
import Layout from './components/Layout'
import Home from './pages/Home'
import Login from './pages/Login'
import Register from './pages/Register'
import Search from './pages/Search'
import CraftsmanProfilePage from './pages/CraftsmanProfile'
import BookService from './pages/BookService'
import CustomerDashboard from './pages/CustomerDashboard'
import CraftsmanDashboard from './pages/CraftsmanDashboard'
import AdminDashboardPage from './pages/AdminDashboard'
import BookingDetails from './pages/BookingDetails'
import Messages from './pages/Messages'
import Chat from './pages/Chat'
import Notifications from './pages/Notifications'
import { EmptyState } from './components/bits'
import Protected from './components/Protected'

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/" element={<Home />} />
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route path="/search" element={<Search />} />
        <Route path="/craftsmen/:id" element={<CraftsmanProfilePage />} />
        <Route path="/book/:id" element={<Protected><BookService /></Protected>} />
        <Route path="/dashboard" element={<Protected><CustomerDashboard /></Protected>} />
        <Route path="/dashboard/craftsman" element={<Protected><CraftsmanDashboard /></Protected>} />
        <Route path="/admin" element={<Protected><AdminDashboardPage /></Protected>} />
        <Route path="/bookings/:id" element={<Protected><BookingDetails /></Protected>} />
        <Route path="/messages" element={<Protected><Messages /></Protected>} />
        <Route path="/messages/:id" element={<Protected><Chat /></Protected>} />
        <Route path="/notifications" element={<Protected><Notifications /></Protected>} />
        <Route path="/404" element={<EmptyState icon="construction" text="الصفحة غير موجودة" />} />
        <Route path="*" element={<Navigate to="/404" replace />} />
      </Route>
    </Routes>
  )
}
