import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { useMe } from '../api/hooks';
import type { UserRole } from '../api/types';
import { LoadingPanel } from '../components/LoadingPanel';
import { ErrorPanel } from '../components/ErrorPanel';
import { ForbiddenPage } from '../pages/ForbiddenPage';

/**
 * Client-side route guard. This is for user experience only — every API endpoint enforces
 * the same rules on the server.
 */
export function RequireAuth({ role, children }: { role?: UserRole; children: ReactNode }) {
  const { data: user, isPending, error } = useMe();
  const location = useLocation();

  if (isPending) return <LoadingPanel label="Checking your session" />;
  if (error) return <ErrorPanel error={error} />;
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search }} />;
  if (role && user.role !== role) return <ForbiddenPage />;

  return <>{children}</>;
}

/** Sends each role to its landing page. */
export function HomeRedirect() {
  const { data: user, isPending } = useMe();
  if (isPending) return <LoadingPanel label="Loading" />;
  if (!user) return <Navigate to="/login" replace />;
  return <Navigate to={user.role === 'Administrator' ? '/admin/requests' : '/requests'} replace />;
}
