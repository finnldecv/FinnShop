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
import { useRegisterMutation } from './api/authApi'
import { applyServerErrors } from './applyServerErrors'
import { FormField } from './FormField'
import { getReturnPath } from './redirect'
import { registerSchema, type RegisterValues } from './schemas'

export default function RegisterPage() {
  useDocumentTitle('Create an account')
  useMetaDescription('Create a FinnShop account to check out and track orders.')
  const navigate = useNavigate()
  const location = useLocation()
  const registerUser = useRegisterMutation()
  const [formError, setFormError] = useState<string | null>(null)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<RegisterValues>({ resolver: zodResolver(registerSchema) })

  const onSubmit = handleSubmit((values) => {
    setFormError(null)
    registerUser.mutate(values, {
      onSuccess: () =>
        navigate(getReturnPath(location.state), { replace: true }),
      onError: (error) =>
        setFormError(
          applyServerErrors(error, setError, ['fullName', 'email', 'password']),
        ),
    })
  })

  return (
    <div className="mx-auto max-w-md py-8">
      <Card>
        <CardHeader>
          <CardTitle className="text-2xl">Create an account</CardTitle>
          <CardDescription>
            Use at least 10 characters with a letter and a digit.
          </CardDescription>
        </CardHeader>
        <CardContent className="space-y-4">
          <form onSubmit={onSubmit} noValidate className="space-y-4">
            <FormField
              id="fullName"
              label="Full name"
              autoComplete="name"
              error={errors.fullName?.message}
              {...register('fullName')}
            />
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
              autoComplete="new-password"
              error={errors.password?.message}
              {...register('password')}
            />
            {formError && (
              <p role="alert" className="text-sm text-state-error">
                {formError}
              </p>
            )}
            <Button
              type="submit"
              className="w-full"
              disabled={registerUser.isPending}
            >
              {registerUser.isPending ? 'Creating account…' : 'Create account'}
            </Button>
          </form>
          <p className="text-sm text-muted-foreground">
            Already have an account?{' '}
            <Link
              to="/login"
              state={location.state}
              className="text-primary underline"
            >
              Sign in
            </Link>
          </p>
        </CardContent>
      </Card>
    </div>
  )
}
