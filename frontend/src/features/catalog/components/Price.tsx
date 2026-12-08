import { cn } from '@/lib/utils'
import { formatPrice } from '@/lib/format'

export function Price({
  value,
  className,
}: {
  value: number | string
  className?: string
}) {
  return (
    <span className={cn('font-semibold tabular-nums', className)}>
      {formatPrice(value)}
    </span>
  )
}
