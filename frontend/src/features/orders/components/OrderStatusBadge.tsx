import { cn } from '@/lib/utils'

const STYLES: Record<string, string> = {
  Paid: 'bg-primary/10 text-primary',
  Shipped: 'bg-primary/10 text-primary',
  Delivered: 'bg-state-success/10 text-state-success',
}
const MUTED = 'bg-bg-surface text-muted-foreground'

export function OrderStatusBadge({ status }: { status: string }) {
  return (
    <span
      className={cn(
        'inline-block rounded-md px-2 py-0.5 text-xs font-semibold',
        STYLES[status] ?? MUTED,
      )}
    >
      {status}
    </span>
  )
}
