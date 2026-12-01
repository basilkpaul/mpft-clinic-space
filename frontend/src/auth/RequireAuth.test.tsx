import { screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { mockApi, renderRoutes, requester } from '../test/utils';
import { RequireAuth } from './RequireAuth';

const routes = [
  { path: '/admin', element: <RequireAuth role="Administrator"><p>Admin area</p></RequireAuth> },
  { path: '/login', element: <p>Login page</p> },
];

describe('RequireAuth', () => {
  it('redirects anonymous users to the login page', async () => {
    mockApi((url) => (url === '/api/auth/me' ? { status: 401, body: { title: 'Unauthorized' } } : undefined));
    renderRoutes(routes, '/admin');
    expect(await screen.findByText('Login page')).toBeInTheDocument();
  });

  it('blocks users without the required role', async () => {
    mockApi((url) => (url === '/api/auth/me' ? { status: 200, body: requester } : undefined));
    renderRoutes(routes, '/admin');
    expect(await screen.findByRole('heading', { name: 'You do not have access to this page' })).toBeInTheDocument();
    expect(screen.queryByText('Admin area')).not.toBeInTheDocument();
  });

  it('renders the page for the right role', async () => {
    mockApi((url) => (url === '/api/auth/me' ? { status: 200, body: { ...requester, role: 'Administrator' } } : undefined));
    renderRoutes(routes, '/admin');
    expect(await screen.findByText('Admin area')).toBeInTheDocument();
  });
});
