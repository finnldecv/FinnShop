import { cn } from '@/lib/utils'

export const LOW_STOCK_THRESHOLD = 5

export function StockBadge({
  quantity,
  className,
}: {
  quantity: number | string
  className?: string
}) {
  const stock = Number(quantity)
  if (stock <= 0)
    return (
      <span className={cn('text-sm font-medium text-state-error', className)}>
        Out of stock
      </span>
    )
  if (stock <= LOW_STOCK_THRESHOLD)
    return (
      <span className={cn('text-sm font-medium text-state-warning', className)}>
        Only {stock} left
      </span>
    )
  return (
    <span className={cn('text-sm font-medium text-state-success', className)}>
      In stock
    </span>
  )
}
