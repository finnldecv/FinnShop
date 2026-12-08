import { Pencil, Plus, Search, Trash2 } from 'lucide-react'
import { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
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
import { Input } from '@/components/ui/input'
import { Pagination } from '@/features/catalog/components/Pagination'
import { Price } from '@/features/catalog/components/Price'
import { useDebouncedValue } from '@/hooks/useDebouncedValue'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { ApiError } from '@/lib/api'
import { cn } from '@/lib/utils'
import { useAdminProducts, useDeactivateProduct } from '../api/adminApi'
import { Table, TableState, Th } from '../components/DataTable'
import type { AdminProduct } from '../types'

export function ProductStatus({ active }: { active: boolean }) {
  return (
    <span
      className={cn(
        'inline-block rounded-md px-2 py-0.5 text-xs font-semibold',
        active
          ? 'bg-state-success/10 text-state-success'
          : 'bg-bg-surface text-muted-foreground',
      )}
    >
      {active ? 'Active' : 'Inactive'}
    </span>
  )
}

export default function AdminProductsPage() {
  useDocumentTitle('Admin: Products')
  const [searchParams, setSearchParams] = useSearchParams()
  const urlSearch = searchParams.get('search') ?? ''
  const page = Math.max(1, Number(searchParams.get('page')) || 1)

  const [text, setText] = useState(urlSearch)
  const debounced = useDebouncedValue(text, 300)
  useEffect(() => {
    if (debounced.trim() !== urlSearch)
      setSearchParams(debounced.trim() ? { search: debounced.trim() } : {}, {
        replace: true,
      })
    // Only react to the typed text, not to URL changes made elsewhere.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [debounced])

  const { data, isPending, isError, refetch } = useAdminProducts({
    search: urlSearch,
    page,
  })
  const [toDeactivate, setToDeactivate] = useState<AdminProduct | null>(null)
  const deactivate = useDeactivateProduct()

  function confirmDeactivate() {
    if (!toDeactivate) return
    const product = toDeactivate
    deactivate.mutate(product.id, {
      onSuccess: () => {
        toast.success(`${product.name} deactivated`)
        setToDeactivate(null)
      },
      onError: (error) => {
        toast.error(
          error instanceof ApiError ? error.message : 'Could not deactivate.',
        )
        setToDeactivate(null)
      },
    })
  }

  const pageCount = data
    ? Math.ceil(Number(data.totalCount) / Number(data.pageSize))
    : 0

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-3xl">Products</h1>
        <Button asChild>
          <Link to="/admin/products/new">
            <Plus className="h-4 w-4" aria-hidden="true" /> New product
          </Link>
        </Button>
      </div>

      <div className="relative max-w-sm">
        <Search
          className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-muted-foreground"
          aria-hidden="true"
        />
        <Input
          type="search"
          aria-label="Search products"
          placeholder="Search products"
          className="pl-9"
          value={text}
          onChange={(e) => setText(e.target.value)}
        />
      </div>

      <TableState
        isPending={isPending}
        isError={isError}
        hasData={!!data}
        isEmpty={!!data && data.items.length === 0}
        emptyTitle={
          urlSearch ? 'No products match your search' : 'No products yet'
        }
        label="Loading products"
        onRetry={() => void refetch()}
      >
        {data && (
          <>
            <Table>
              <thead>
                <tr>
                  <Th>Name</Th>
                  <Th>Category</Th>
                  <Th className="text-right">Price</Th>
                  <Th className="text-right">Stock</Th>
                  <Th>Status</Th>
                  <Th className="text-right">Actions</Th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {data.items.map((product) => (
                  <tr key={product.id}>
                    <td className="px-4 py-3 font-medium">{product.name}</td>
                    <td className="px-4 py-3 text-muted-foreground">
                      {product.categoryName}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Price value={product.price} className="font-normal" />
                    </td>
                    <td className="px-4 py-3 text-right tabular-nums">
                      {Number(product.stockQuantity)}
                    </td>
                    <td className="px-4 py-3">
                      <ProductStatus active={product.isActive} />
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex justify-end gap-1">
                        <Button
                          asChild
                          variant="ghost"
                          size="icon"
                          aria-label={`Edit ${product.name}`}
                        >
                          <Link to={`/admin/products/${product.id}/edit`}>
                            <Pencil className="h-4 w-4" />
                          </Link>
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Deactivate ${product.name}`}
                          disabled={!product.isActive}
                          onClick={() => setToDeactivate(product)}
                        >
                          <Trash2 className="h-4 w-4" />
                        </Button>
                      </div>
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

      <Dialog
        open={toDeactivate !== null}
        onOpenChange={(open) => !open && setToDeactivate(null)}
      >
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Deactivate product?</DialogTitle>
            <DialogDescription>
              {toDeactivate?.name} will disappear from the store. Existing
              orders keep their details, and you can reactivate it by editing
              the product.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter>
            <Button variant="outline" onClick={() => setToDeactivate(null)}>
              Cancel
            </Button>
            <Button
              variant="destructive"
              disabled={deactivate.isPending}
              onClick={confirmDeactivate}
            >
              {deactivate.isPending ? 'Deactivating…' : 'Deactivate'}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  )
}
