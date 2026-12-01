import type { ReactElement } from 'react';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { vi } from 'vitest';

export const regions = [
  {
    id: 1,
    name: 'Shropshire',
    sites: [
      { id: 11, name: 'Oswestry Community Clinic', buildings: [{ id: 111, name: 'Beech House' }, { id: 112, name: 'Sycamore House' }] },
      { id: 12, name: 'Shrewsbury Integrated Care Centre', buildings: [{ id: 121, name: 'Rowan House' }] },
    ],
  },
  {
    id: 2,
    name: 'Staffordshire',
    sites: [{ id: 21, name: 'Stafford Community Health Hub', buildings: [{ id: 211, name: 'Alder House' }] }],
  },
];

export const requester = { id: 5, fullName: 'Riley Green', email: 'riley.green@example.nhs.uk', role: 'Requester' };

type Handler = (url: string, init?: RequestInit) => { status: number; body?: unknown } | undefined;

/** Stubs window.fetch with a simple router of handlers; records every call for assertions. */
export function mockApi(handler: Handler) {
  const calls: { url: string; init?: RequestInit }[] = [];
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = typeof input === 'string' ? input : input.toString();
    calls.push({ url, init });
    const result = handler(url, init) ?? { status: 404, body: { title: 'Not found' } };
    return new Response(result.body === undefined ? null : JSON.stringify(result.body), {
      status: result.status,
      headers: { 'Content-Type': 'application/json' },
    });
  });
  vi.stubGlobal('fetch', fetchMock);
  return calls;
}

export function renderRoutes(routes: { path: string; element: ReactElement }[], initialPath: string) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } });
  const router = createMemoryRouter(routes, { initialEntries: [initialPath] });
  return { router, ...render(<QueryClientProvider client={client}><RouterProvider router={router} /></QueryClientProvider>) };
}
