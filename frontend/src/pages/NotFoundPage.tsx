import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { Link } from 'react-router-dom'

export default function NotFoundPage() {
  useDocumentTitle('Page not found')
  return (
    <section className="py-16 text-center">
      <h1 className="text-3xl">Page not found</h1>
      <p className="mt-2 text-muted-foreground">
        The page you are looking for does not exist.
      </p>
      <Link to="/" className="mt-4 inline-block text-primary underline">
        Back to the shop
      </Link>
    </section>
  )
}
