import { Link, useParams } from 'react-router-dom'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/features/catalog/components/ViewStates'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { ApiError } from '@/lib/api'
import { useOrder } from './api/ordersApi'
import { OrderView } from './components/OrderView'

export function OrderPageBody({ confirmation }: { confirmation: boolean }) {
  const { id } = useParams()
  const { data: order, isPending, isError, error, refetch } = useOrder(id)

  if (isError && error instanceof ApiError && error.status === 404)
    return (
      <div className="rounded-lg border border-dashed border-border py-12 text-center">
        <p className="font-semibold">Order not found</p>
        <Link to="/orders" className="mt-2 inline-block text-primary underline">
          Back to your orders
        </Link>
      </div>
    )
  if (isError) return <ErrorState onRetry={() => void refetch()} />
  if (isPending)
    return (
      <div
        className="space-y-4"
        role="status"
        aria-busy="true"
        aria-label="Loading order"
      >
        <Skeleton className="h-9 w-1/3" />
        <Skeleton className="h-48 w-full" />
      </div>
    )
  return <OrderView order={order} confirmation={confirmation} />
}

export default function OrderDetailPage() {
  useDocumentTitle('Order details')
  return <OrderPageBody confirmation={false} />
}
