import type { ReactNode } from 'react'
import { Skeleton } from '@/components/ui/skeleton'
import {
  EmptyState,
  ErrorState,
} from '@/features/catalog/components/ViewStates'

/** Loading, error, and empty states shared by the admin tables. */
export function TableState({
  isPending,
  isError,
  hasData,
  isEmpty,
  emptyTitle,
  label,
  onRetry,
  children,
}: {
  isPending: boolean
  isError: boolean
  hasData: boolean
  isEmpty: boolean
  emptyTitle: string
  label: string
  onRetry: () => void
  children: ReactNode
}) {
  if (isError && !hasData) return <ErrorState onRetry={onRetry} />
  if (isPending)
    return (
      <div
        className="space-y-2"
        role="status"
        aria-busy="true"
        aria-label={label}
      >
        {[0, 1, 2, 3].map((i) => (
          <Skeleton key={i} className="h-12 w-full" />
        ))}
      </div>
    )
  if (isEmpty) return <EmptyState title={emptyTitle} />
  return <>{children}</>
}

export function Table({ children }: { children: ReactNode }) {
  return (
    <div className="overflow-x-auto rounded-lg border border-border">
      <table className="w-full min-w-[36rem] text-left text-sm">
        {children}
      </table>
    </div>
  )
}

export function Th({
  children,
  className,
}: {
  children?: ReactNode
  className?: string
}) {
  return (
    <th
      scope="col"
      className={`bg-bg-surface px-4 py-2 font-semibold text-muted-foreground ${className ?? ''}`}
    >
      {children}
    </th>
  )
}
