import { ArrowLeft, Package, ShoppingBag } from 'lucide-react'
import { NavLink, Outlet } from 'react-router-dom'
import { cn } from '@/lib/utils'

const LINKS = [
  { to: '/admin/products', label: 'Products', icon: ShoppingBag },
  { to: '/admin/orders', label: 'Orders', icon: Package },
] as const

export function AdminLayout() {
  return (
    <div className="min-h-screen md:flex">
      <a
        href="#admin-content"
        className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-50 focus:rounded-md focus:bg-background focus:px-3 focus:py-2 focus:text-sm focus:font-semibold focus:shadow-md"
      >
        Skip to main content
      </a>
      <aside className="border-b border-border bg-bg-surface md:w-56 md:shrink-0 md:border-b-0 md:border-r">
        <div className="flex items-center justify-between px-4 py-3 md:block md:py-5">
          <span className="text-lg font-semibold">FinnShop Admin</span>
          <NavLink
            to="/"
            className="flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground md:mt-1"
          >
            <ArrowLeft className="h-4 w-4" aria-hidden="true" /> Back to store
          </NavLink>
        </div>
        <nav
          aria-label="Admin"
          className="flex gap-1 px-3 pb-3 md:flex-col md:pb-0"
        >
          {LINKS.map(({ to, label, icon: Icon }) => (
            <NavLink
              key={to}
              to={to}
              className={({ isActive }) =>
                cn(
                  'flex items-center gap-2 rounded-md px-3 py-2 text-sm font-medium hover:bg-background',
                  isActive
                    ? 'bg-background text-primary shadow-xs'
                    : 'text-muted-foreground',
                )
              }
            >
              <Icon className="h-4 w-4" aria-hidden="true" /> {label}
            </NavLink>
          ))}
        </nav>
      </aside>
      <main
        id="admin-content"
        tabIndex={-1}
        className="min-w-0 flex-1 p-4 focus:outline-none md:p-8"
      >
        <Outlet />
      </main>
    </div>
  )
}
