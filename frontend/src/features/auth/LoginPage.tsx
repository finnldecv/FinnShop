import { useMetaDescription } from '@/hooks/useMetaDescription'
import { useDocumentTitle } from '@/hooks/useDocumentTitle'
import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { Button } from '@/components/ui/button'
import {
  Card,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '@/components/ui/card'
import { useLoginMutation } from './api/authApi'
import { applyServerErrors } from './applyServerErrors'
import { FormField } from './FormField'
import { getReturnPath } from './redirect'
import { loginSchema, type LoginValues } from './schemas'

export function LoginForm({ onSuccess }: { onSuccess: () => void }) {
  const login = useLoginMutation()
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<LoginValues>({ resolver: zodResolver(loginSchema) })

  const onSubmit = handleSubmit((values) => {
    setFormError(null)
    login.mutate(values, {
      onSuccess,
      onError: (error) =>
        setFormError(applyServerErrors(error, setError, ['email', 'password'])),
    })
  })

  return (
    <form onSubmit={onSubmit} noValidate className="space-y-4">
      <FormField
        id="email"
        label="Email"
        type="email"
        autoComplete="email"
        error={errors.email?.message}
        {...register('email')}
      />
      <FormField
        id="password"
        label="Password"
        type="password"
        autoComplete="current-password"
        error={errors.password?.message}
        {...register('password')}
      />
      {formError && (
        <p role="alert" className="text-sm text-state-error">
          {formError}
        </p>
      )}
      <Button type="submit" className="w-full" disabled={login.isPending}>
        {login.isPending ? 'Signing in…' : 'Sign in'}
      </Button>
    </form>
  )
}

export default function LoginPage() {
  useDocumentTitle('Sign in')
  useMetaDescription('Sign in to your FinnShop account.')
  const navigate = useNavigate()
  const location = useLocation()

  return (
    <div className="mx-auto max-w-md py-8">
      <Card>
        <CardHeader>
          <CardTitle className="text-2xl">Sign in</CardTitle>
          <CardDescription>Welcome back to FinnShop.</CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <LoginForm
            onSuccess={() =>
              navigate(getReturnPath(location.state), { replace: true })
            }
          />
          <p className="text-sm text-muted-foreground">
            New here?{' '}
            <Link
              to="/register"
              state={location.state}
              className="text-primary underline"
            >
              Create an account
            </Link>
          </p>
        </CardContent>
      </Card>
    </div>
  )
}
