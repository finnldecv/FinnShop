import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { Link, Navigate, Outlet, useLocation } from 'react-router-dom'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuth } from './useAuth'

function GuardLoading() {
  return (
    <div
      className="space-y-3"
      role="status"
      aria-busy="true"
      aria-label="Loading"
    >
      <Skeleton className="h-8 w-1/3" />
      <Skeleton className="h-32 w-full" />
    </div>
  )
}

function AccessDenied() {
  useDocumentTitle('Access denied')
  return (
    <div role="alert" className="py-16 text-center">
      <h1 className="text-2xl">Access denied</h1>
      <p className="mt-2 text-muted-foreground">
        You do not have permission to view this page.
      </p>
      <Link to="/" className="mt-4 inline-block text-primary underline">
        Back to the shop
      </Link>
    </div>
  )
}

export function RequireAuth() {
  const { status } = useAuth()
  const location = useLocation()

  if (status === 'loading') return <GuardLoading />
  if (status === 'anonymous')
    return <Navigate to="/login" replace state={{ from: location }} />
  return <Outlet />
}

export function RequireAdmin() {
  const { status, isAdmin } = useAuth()
  const location = useLocation()

  if (status === 'loading') return <GuardLoading />
  if (status === 'anonymous')
    return <Navigate to="/login" replace state={{ from: location }} />
  if (!isAdmin) {
    return <AccessDenied />
  }
  return <Outlet />
}
