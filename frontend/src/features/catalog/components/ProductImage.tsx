import { ImageOff } from 'lucide-react'
import { useState } from 'react'
import { cn } from '@/lib/utils'

export function ProductImage({
  src,
  alt,
  className,
}: {
  src: string | null
  alt: string
  className?: string
}) {
  const [failed, setFailed] = useState(false)
  return (
    <div
      className={cn(
        'aspect-square overflow-hidden rounded-lg bg-bg-surface',
        className,
      )}
    >
      {src && !failed ? (
        <img
          src={src}
          alt={alt}
          loading="lazy"
          decoding="async"
          onError={() => setFailed(true)}
          className="h-full w-full object-cover"
        />
      ) : (
        <div
          className="flex h-full w-full items-center justify-center text-muted-foreground"
          role={alt ? 'img' : undefined}
          aria-label={alt ? 'No image available' : undefined}
          aria-hidden={alt ? undefined : true}
        >
          <ImageOff className="h-8 w-8" aria-hidden="true" />
        </div>
      )}
    </div>
  )
}
