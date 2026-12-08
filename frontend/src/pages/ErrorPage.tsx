import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { isRouteErrorResponse, Link, useRouteError } from 'react-router-dom'

export default function ErrorPage() {
  useDocumentTitle('Something went wrong')
  const error = useRouteError()
  const detail = isRouteErrorResponse(error)
    ? `${error.status} ${error.statusText}`
    : null

  return (
    <section role="alert" className="mx-auto max-w-md px-4 py-24 text-center">
      <h1 className="text-3xl">Something went wrong</h1>
      <p className="mt-2 text-muted-foreground">
        An unexpected error occurred. {detail}
      </p>
      <Link
        to="/"
        reloadDocument
        className="mt-4 inline-block text-primary underline"
      >
        Back to the shop
      </Link>
    </section>
  )
}
