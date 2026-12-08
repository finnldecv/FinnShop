import { useState } from 'react'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { ApiError } from '@/lib/api'
import { useUpdateOrderStatus } from '../api/adminApi'
import { nextStatuses, type OrderStatusName } from '../types'

const ACTION_LABEL: Record<OrderStatusName, string> = {
  Pending: 'Mark pending',
  Paid: 'Mark paid',
  Shipped: 'Mark as shipped',
  Delivered: 'Mark as delivered',
  Cancelled: 'Cancel order',
}

/** Offers only the statuses the order can move to next. Cancelling asks first. */
export function StatusControl({
  orderId,
  status,
}: {
  orderId: string
  status: string
}) {
  const update = useUpdateOrderStatus(orderId)
  const [confirmCancel, setConfirmCancel] = useState(false)
  const options = nextStatuses(status)

  function change(next: OrderStatusName) {
    update.mutate(next, {
      onSuccess: () => toast.success(`Order marked as ${next.toLowerCase()}`),
      onError: (error) =>
        toast.error(
          error instanceof ApiError ? error.message : 'Could not update.',
        ),
      onSettled: () => setConfirmCancel(false),
    })
  }

  if (options.length === 0)
    return (
      <p className="text-sm text-muted-foreground">
        This order is {status.toLowerCase()}; no further changes are possible.
      </p>
    )

  return (
    <>
      <div className="flex flex-wrap gap-2">
        {options.map((next) => (
          <Button
            key={next}
            variant={next === 'Cancelled' ? 'outline' : 'default'}
            disabled={update.isPending}
            onClick={() =>
              next === 'Cancelled' ? setConfirmCancel(true) : change(next)
            }
          >
            {ACTION_LABEL[next]}
          </Button>
        ))}
      </div>
      <Dialog open={confirmCancel} onOpenChange={setConfirmCancel}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Cancel this order?</DialogTitle>
            <DialogDescription>
              The items go back into stock. This cannot be undone.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setConfirmCancel(false)}>
              Keep order
            </Button>
            <Button
              variant="destructive"
              disabled={update.isPending}
              onClick={() => change('Cancelled')}
            >
              {update.isPending ? 'Cancelling…' : 'Cancel order'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  )
}
