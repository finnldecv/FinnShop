/** Shown while the first route chunk loads. */
export default function LoadingFallback() {
  return (
    <p role="status" className="py-24 text-center text-muted-foreground">
      Loading…
    </p>
  )
}
