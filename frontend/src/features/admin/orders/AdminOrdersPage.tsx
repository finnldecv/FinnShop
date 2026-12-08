import { Link, useSearchParams } from 'react-router-dom'
import { Label } from '@/components/ui/label'
import { Pagination } from '@/features/catalog/components/Pagination'
import { Price } from '@/features/catalog/components/Price'
import { OrderStatusBadge } from '@/features/orders/components/OrderStatusBadge'
import { orderNumber } from '@/features/orders/types'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { formatDate } from '@/lib/format'
import { useAdminOrders } from '../api/adminApi'
import { Table, TableState, Th } from '../components/DataTable'
import { SELECT_CLASS } from '../components/styles'
import { isOrderStatus, ORDER_STATUSES } from '../types'

export default function AdminOrdersPage() {
  useDocumentTitle('Admin: Orders')
  const [searchParams, setSearchParams] = useSearchParams()
  const statusParam = searchParams.get('status')
  const status = isOrderStatus(statusParam) ? statusParam : undefined
  const page = Math.max(1, Number(searchParams.get('page')) || 1)
  const { data, isPending, isError, refetch } = useAdminOrders({ status, page })

  const pageCount = data
    ? Math.ceil(Number(data.totalCount) / Number(data.pageSize))
    : 0

  return (
    <div className="space-y-6">
      <h1 className="text-3xl">Orders</h1>

      <div className="max-w-xs space-y-1.5">
        <Label htmlFor="status-filter">Status</Label>
        <select
          id="status-filter"
          className={SELECT_CLASS}
          value={status ?? ''}
          onChange={(e) =>
            setSearchParams(e.target.value ? { status: e.target.value } : {})
          }
        >
          <option value="">All statuses</option>
          {ORDER_STATUSES.map((s) => (
            <option key={s} value={s}>
              {s}
            </option>
          ))}
        </select>
      </div>

      <TableState
        isPending={isPending}
        isError={isError}
        hasData={!!data}
        isEmpty={!!data && data.items.length === 0}
        emptyTitle={
          status ? `No ${status.toLowerCase()} orders` : 'No orders yet'
        }
        label="Loading orders"
        onRetry={() => void refetch()}
      >
        {data && (
          <>
            <Table>
              <thead>
                <tr>
                  <Th>Order</Th>
                  <Th>Customer</Th>
                  <Th>Date</Th>
                  <Th>Status</Th>
                  <Th className="text-right">Total</Th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {data.items.map((order) => (
                  <tr key={order.id}>
                    <td className="px-4 py-3 font-medium">
                      <Link
                        to={`/admin/orders/${order.id}`}
                        className="text-primary underline"
                      >
                        {orderNumber(order.id)}
                      </Link>
                    </td>
                    <td className="px-4 py-3">
                      <span className="block">{order.customer.fullName}</span>
                      <span className="block text-xs text-muted-foreground">
                        {order.customer.email}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-muted-foreground">
                      {formatDate(order.createdAt)}
                    </td>
                    <td className="px-4 py-3">
                      <OrderStatusBadge status={order.status} />
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Price value={order.total} className="font-normal" />
                    </td>
                  </tr>
                ))}
              </tbody>
            </Table>
            <Pagination
              page={page}
              pageCount={pageCount}
              onPageChange={(next) => {
                const params = new URLSearchParams(searchParams)
                if (next > 1) params.set('page', String(next))
                else params.delete('page')
                setSearchParams(params)
              }}
            />
          </>
        )}
      </TableState>
    </div>
  )
}
