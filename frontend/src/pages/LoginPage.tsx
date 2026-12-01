import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { z } from 'zod';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { ApiError } from '../api/client';
import { useLogin, useMe } from '../api/hooks';
import { Banner } from '../components/Banner';
import { ErrorSummary } from '../components/ErrorSummary';
import { TextField } from '../components/FormFields';
import { PageHeading } from '../components/PageHeading';

const loginSchema = z.object({
  email: z.string().trim().min(1, 'Enter your email address.'),
  password: z.string().min(1, 'Enter your password.'),
});
type LoginValues = z.infer<typeof loginSchema>;

export function LoginPage() {
  const { data: user } = useMe();
  const login = useLogin();
  const navigate = useNavigate();
  const location = useLocation();
  const [attempt, setAttempt] = useState(0);
  const from = (location.state as { from?: string } | null)?.from;

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginValues>({ resolver: zodResolver(loginSchema), defaultValues: { email: '', password: '' } });

  if (user) {
    return <Navigate to={from ?? '/'} replace />;
  }

  const onSubmit = async (values: LoginValues) => {
    try {
      const signedIn = await login.mutateAsync(values);
      const landing = signedIn.role === 'Administrator' ? '/admin/requests' : '/requests';
      navigate(from ?? landing, { replace: true });
    } catch {
      setAttempt((a) => a + 1);
    }
  };

  const summary = [
    ...(errors.email?.message ? [{ field: 'email', message: errors.email.message }] : []),
    ...(errors.password?.message ? [{ field: 'password', message: errors.password.message }] : []),
  ];

  const failure =
    login.error instanceof ApiError && login.error.status !== 400 ? login.error.message : login.error ? login.error.message : null;

  return (
    <div className="mx-auto max-w-lg">
      <PageHeading title="Sign in">Sign in to Clinic Space</PageHeading>
      <p className="mb-6 text-lg text-nhs-secondary">
        Request clinical rooms across MPFT sites and track the status of your requests.
      </p>

      {failure && (
        <Banner tone="error" title="Sign in failed" focus key={attempt}>
          {failure}
        </Banner>
      )}
      <ErrorSummary errors={summary} focusKey={attempt} />

      <form noValidate onSubmit={handleSubmit(onSubmit, () => setAttempt((a) => a + 1))} className="card">
        <TextField
          id="email"
          label="Email address"
          type="email"
          autoComplete="username"
          spellCheck={false}
          error={errors.email?.message}
          registration={register('email')}
        />
        <TextField
          id="password"
          label="Password"
          type="password"
          autoComplete="current-password"
          error={errors.password?.message}
          registration={register('password')}
        />
        <button type="submit" className="btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in…' : 'Sign in'}
        </button>
      </form>

      <p className="mt-6 text-sm text-nhs-secondary">
        In a live Trust environment sign-in would use your NHS / Microsoft Entra account.
      </p>
    </div>
  );
}
