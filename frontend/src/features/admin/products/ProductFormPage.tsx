import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { toast } from 'sonner'
import { Button } from '@/components/ui/button'
import { Card, CardContent } from '@/components/ui/card'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { applyServerErrors } from '@/features/auth/applyServerErrors'
import { FormField } from '@/features/auth/FormField'
import { useCategories } from '@/features/catalog/api/catalogApi'
import { ErrorState } from '@/features/catalog/components/ViewStates'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { ApiError } from '@/lib/api'
import {
  ImageUploadError,
  useAdminProduct,
  useSaveProduct,
} from '../api/adminApi'
import { SELECT_CLASS } from '../components/styles'
import { ImageUpload } from '../components/ImageUpload'
import type { AdminProduct } from '../types'
import {
  PRODUCT_FIELDS,
  productSchema,
  type ProductFormValues,
} from './schemas'

function toValues(product: AdminProduct | null): ProductFormValues {
  return {
    name: product?.name ?? '',
    categoryId: product?.categoryId ?? '',
    description: product?.description ?? '',
    price: product ? String(product.price) : '',
    stockQuantity: product ? String(product.stockQuantity) : '0',
    isActive: product?.isActive ?? true,
  }
}

function ProductForm({ product }: { product: AdminProduct | null }) {
  const navigate = useNavigate()
  const categories = useCategories()
  const save = useSaveProduct()
  const [image, setImage] = useState<File | null>(null)
  const [imageError, setImageError] = useState<string | null>(null)
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    control,
    formState: { errors },
  } = useForm<ProductFormValues>({
    resolver: zodResolver(productSchema),
    defaultValues: toValues(product),
  })

  const onSubmit = handleSubmit((values) => {
    setFormError(null)
    save.mutate(
      {
        id: product?.id,
        isActive: values.isActive,
        image,
        payload: {
          name: values.name,
          description: values.description,
          price: Number(values.price),
          stockQuantity: Number(values.stockQuantity),
          categoryId: values.categoryId,
        },
      },
      {
        onSuccess: () => {
          toast.success(product ? 'Product updated' : 'Product created')
          void navigate('/admin/products')
        },
        onError: (error) => {
          if (error instanceof ImageUploadError) {
            toast.error(error.message)
            // The product exists now, so continue in edit mode to retry the image.
            void navigate(`/admin/products/${error.product.id}/edit`, {
              replace: true,
            })
            return
          }
          // The server reports image problems on `file`.
          if (error instanceof ApiError && error.fieldErrors.file?.[0])
            setImageError(error.fieldErrors.file[0])
          const message = applyServerErrors(error, setError, PRODUCT_FIELDS)
          if (
            message &&
            !(error instanceof ApiError && error.fieldErrors.file)
          ) {
            setFormError(message)
            toast.error(message)
          }
        },
      },
    )
  })

  return (
    <form onSubmit={onSubmit} noValidate className="max-w-2xl">
      <Card>
        <CardContent className="space-y-4 pt-6">
          <FormField
            id="name"
            label="Name"
            error={errors.name?.message}
            {...register('name')}
          />
          <div className="space-y-1.5">
            <Label htmlFor="categoryId">Category</Label>
            <select
              id="categoryId"
              className={SELECT_CLASS}
              aria-invalid={errors.categoryId ? true : undefined}
              aria-describedby={
                errors.categoryId ? 'categoryId-error' : undefined
              }
              {...register('categoryId')}
            >
              <option value="">Choose a category</option>
              {categories.data?.map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
            {categories.isError && (
              <p role="alert" className="text-sm text-state-error">
                Categories could not be loaded.{' '}
                <button
                  type="button"
                  className="underline"
                  onClick={() => void categories.refetch()}
                >
                  Try again
                </button>
              </p>
            )}
            {errors.categoryId && (
              <p
                id="categoryId-error"
                role="alert"
                className="text-sm text-state-error"
              >
                {errors.categoryId.message}
              </p>
            )}
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="description">Description</Label>
            <textarea
              id="description"
              rows={5}
              aria-invalid={errors.description ? true : undefined}
              aria-describedby={
                errors.description ? 'description-error' : undefined
              }
              className="w-full rounded-md border border-input bg-background px-3 py-2 text-sm shadow-xs focus-visible:outline-none focus-visible:ring-[3px] focus-visible:ring-ring/50"
              {...register('description')}
            />
            {errors.description && (
              <p
                id="description-error"
                role="alert"
                className="text-sm text-state-error"
              >
                {errors.description.message}
              </p>
            )}
          </div>
          <div className="grid gap-4 sm:grid-cols-2">
            <FormField
              id="price"
              label="Price"
              inputMode="decimal"
              error={errors.price?.message}
              {...register('price')}
            />
            <FormField
              id="stockQuantity"
              label="Stock"
              inputMode="numeric"
              error={errors.stockQuantity?.message}
              {...register('stockQuantity')}
            />
          </div>
          <ImageUpload
            currentUrl={product?.imageUrl ?? null}
            name={product?.name ?? ''}
            error={imageError}
            onChange={(file, problem) => {
              setImage(file)
              setImageError(problem)
            }}
          />
          <Controller
            control={control}
            name="isActive"
            render={({ field }) => (
              <label className="flex items-center gap-2 text-sm">
                <input
                  type="checkbox"
                  className="h-4 w-4 accent-primary"
                  checked={field.value}
                  onChange={(e) => field.onChange(e.target.checked)}
                />
                Active (visible in the store)
              </label>
            )}
          />
          {formError && (
            <p role="alert" className="text-sm text-state-error">
              {formError}
            </p>
          )}
          <div className="flex gap-2">
            <Button type="submit" disabled={save.isPending}>
              {save.isPending
                ? 'Saving…'
                : product
                  ? 'Save changes'
                  : 'Create product'}
            </Button>
            <Button asChild variant="outline">
              <Link to="/admin/products">Cancel</Link>
            </Button>
          </div>
        </CardContent>
      </Card>
    </form>
  )
}

export default function ProductFormPage() {
  const { id } = useParams()
  const editing = id !== undefined
  useDocumentTitle(editing ? 'Admin: Edit product' : 'Admin: New product')
  const { data, isPending, isError, refetch } = useAdminProduct(id)

  let body
  if (!editing) body = <ProductForm product={null} />
  else if (isError) body = <ErrorState onRetry={() => void refetch()} />
  else if (isPending)
    body = (
      <div
        className="space-y-3"
        role="status"
        aria-busy="true"
        aria-label="Loading product"
      >
        <Skeleton className="h-9 w-full" />
        <Skeleton className="h-48 w-full" />
      </div>
    )
  else if (!data)
    body = (
      <div className="rounded-lg border border-dashed border-border py-12 text-center">
        <p className="font-semibold">Product not found</p>
        <Link
          to="/admin/products"
          className="mt-2 inline-block text-primary underline"
        >
          Back to products
        </Link>
      </div>
    )
  else body = <ProductForm key={data.id + data.imageUrl} product={data} />

  return (
    <div className="space-y-6">
      <h1 className="text-3xl">{editing ? 'Edit product' : 'New product'}</h1>
      {body}
    </div>
  )
}
