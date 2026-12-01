import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from './client';
import type {
  AdminRequestQuery,
  CreateRequestPayload,
  PagedResult,
  Region,
  RequestDetail,
  RequestSummary,
  UserProfile,
} from './types';

export const queryKeys = {
  me: ['me'] as const,
  locations: ['locations'] as const,
  myRequests: ['requests', 'mine'] as const,
  request: (id: number) => ['requests', 'detail', id] as const,
  adminRequests: (query: AdminRequestQuery) => ['requests', 'admin', query] as const,
};

/** Current user, or null when not signed in. */
export function useMe() {
  return useQuery({
    queryKey: queryKeys.me,
    queryFn: async ({ signal }) => {
      try {
        return await api<UserProfile>('/api/auth/me', { signal });
      } catch (error) {
        if (error instanceof ApiError && error.status === 401) return null;
        throw error;
      }
    },
    staleTime: 5 * 60_000,
    retry: false,
  });
}

export function useLogin() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (credentials: { email: string; password: string }) =>
      api<UserProfile>('/api/auth/login', { method: 'POST', body: credentials }),
    onSuccess: (user) => {
      client.clear();
      client.setQueryData(queryKeys.me, user);
    },
  });
}

export function useLogout() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: () => api<void>('/api/auth/logout', { method: 'POST' }),
    onSettled: () => {
      client.clear();
      client.setQueryData(queryKeys.me, null);
    },
  });
}

export function useLocations() {
  return useQuery({
    queryKey: queryKeys.locations,
    queryFn: ({ signal }) => api<Region[]>('/api/locations', { signal }),
    staleTime: Infinity, // reference data
  });
}

export function useMyRequests() {
  return useQuery({
    queryKey: queryKeys.myRequests,
    queryFn: ({ signal }) => api<RequestSummary[]>('/api/requests/mine', { signal }),
  });
}

export function useRequest(id: number) {
  return useQuery({
    queryKey: queryKeys.request(id),
    queryFn: ({ signal }) => api<RequestDetail>(`/api/requests/${id}`, { signal }),
    enabled: Number.isInteger(id) && id > 0,
    retry: (count, error) => !(error instanceof ApiError && error.status < 500) && count < 2,
  });
}

export function buildAdminQueryString(query: AdminRequestQuery): string {
  const params = new URLSearchParams();
  if (query.status) params.set('status', query.status);
  if (query.search?.trim()) params.set('search', query.search.trim());
  if (query.sortBy) params.set('sortBy', query.sortBy);
  if (query.descending !== undefined) params.set('descending', String(query.descending));
  if (query.page) params.set('page', String(query.page));
  if (query.pageSize) params.set('pageSize', String(query.pageSize));
  return params.toString();
}

export function useAdminRequests(query: AdminRequestQuery) {
  return useQuery({
    queryKey: queryKeys.adminRequests(query),
    queryFn: ({ signal }) =>
      api<PagedResult<RequestSummary>>(`/api/admin/requests?${buildAdminQueryString(query)}`, { signal }),
    placeholderData: keepPreviousData,
  });
}

export function useCreateRequest() {
  const client = useQueryClient();
  return useMutation({
    mutationFn: (payload: CreateRequestPayload) => api<RequestDetail>('/api/requests', { method: 'POST', body: payload }),
    onSuccess: (created) => {
      client.setQueryData(queryKeys.request(created.id), created);
      void client.invalidateQueries({ queryKey: queryKeys.myRequests });
    },
  });
}

export function useDecideRequest(id: number) {
  const client = useQueryClient();
  return useMutation({
    mutationFn: ({ decision, comment }: { decision: 'accept' | 'reject'; comment: string }) =>
      api<RequestDetail>(`/api/admin/requests/${id}/${decision}`, {
        method: 'POST',
        body: { comment: comment.trim() || null },
      }),
    onSuccess: (updated) => {
      client.setQueryData(queryKeys.request(id), updated);
      void client.invalidateQueries({ queryKey: ['requests', 'admin'] });
    },
    onError: (error) => {
      // Someone else may have decided it: refresh so the page shows the real state.
      if (error instanceof ApiError && error.status === 409) {
        void client.invalidateQueries({ queryKey: queryKeys.request(id) });
      }
    },
  });
}
