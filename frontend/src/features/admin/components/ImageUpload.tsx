import { useEffect, useState } from 'react'
import { Label } from '@/components/ui/label'
import { ProductImage } from '@/features/catalog/components/ProductImage'
import { IMAGE_TYPES, validateImage } from '../products/schemas'

export function ImageUpload({
  currentUrl,
  name,
  error,
  onChange,
}: {
  currentUrl: string | null
  name: string
  error?: string | null
  onChange: (file: File | null, error: string | null) => void
}) {
  const [preview, setPreview] = useState<string | null>(null)

  useEffect(
    () => () => {
      if (preview) URL.revokeObjectURL(preview)
    },
    [preview],
  )

  return (
    <div className="space-y-2">
      <Label htmlFor="product-image">Image</Label>
      <ProductImage
        src={preview ?? currentUrl}
        alt={name || 'Product image preview'}
        className="w-40"
      />
      <input
        id="product-image"
        type="file"
        accept={IMAGE_TYPES.join(',')}
        aria-invalid={error ? true : undefined}
        aria-describedby={
          error
            ? 'product-image-help product-image-error'
            : 'product-image-help'
        }
        className="block w-full text-sm file:mr-3 file:rounded-md file:border file:border-border file:bg-bg-surface file:px-3 file:py-1.5 file:text-sm"
        onChange={(event) => {
          const file = event.target.files?.[0] ?? null
          const problem = file ? validateImage(file) : null
          if (file && !problem) setPreview(URL.createObjectURL(file))
          else setPreview(null)
          if (problem) event.target.value = ''
          onChange(file && !problem ? file : null, problem)
        }}
      />
      <p id="product-image-help" className="text-xs text-muted-foreground">
        JPEG, PNG, or WebP, up to 2 MB.
      </p>
      {error && (
        <p
          id="product-image-error"
          role="alert"
          className="text-sm text-state-error"
        >
          {error}
        </p>
      )}
    </div>
  )
}
