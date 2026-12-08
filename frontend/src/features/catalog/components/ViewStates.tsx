import { Button } from '@/components/ui/button'

export function EmptyState({
  title,
  action,
}: {
  title: string
  action?: { label: string; onClick: () => void }
}) {
  return (
    <div className="rounded-lg border border-dashed border-border py-12 text-center">
      <p className="font-semibold">{title}</p>
      {action && (
        <Button variant="outline" className="mt-4" onClick={action.onClick}>
          {action.label}
        </Button>
      )}
    </div>
  )
}

export function ErrorState({
  message = 'Something went wrong while loading this page.',
  onRetry,
}: {
  message?: string
  onRetry: () => void
}) {
  return (
    <div
      role="alert"
      className="rounded-lg border border-border py-12 text-center"
    >
      <p className="text-state-error">{message}</p>
      <Button variant="outline" className="mt-4" onClick={onRetry}>
        Try again
      </Button>
    </div>
  )
}
