import { useState, type FormEvent } from 'react';
import { useSearchParams } from 'react-router';
import { useAdminRequests } from '../api/hooks';
import type { AdminRequestQuery, RequestSortField, RequestStatus } from '../api/types';
import { ErrorPanel } from '../components/ErrorPanel';
import { LoadingPanel } from '../components/LoadingPanel';
import { PageHeading } from '../components/PageHeading';
import { RequestsTable } from '../components/RequestsTable';

const statuses: (RequestStatus | '')[] = ['', 'Submitted', 'Accepted', 'Rejected'];
const sorts: { value: string; label: string }[] = [
  { value: 'Submitted:desc', label: 'Newest submitted first' },
  { value: 'Submitted:asc', label: 'Oldest submitted first' },
  { value: 'Start:asc', label: 'Soonest start first' },
  { value: 'Start:desc', label: 'Latest start first' },
  { value: 'Requester:asc', label: 'Requester A–Z' },
  { value: 'Status:asc', label: 'Status' },
];
const PAGE_SIZE = 10;

/** Filters live in the URL so views can be bookmarked, shared and survive refresh/back. */
function readQuery(params: URLSearchParams): AdminRequestQuery {
  const [sortBy = 'Submitted', direction = 'desc'] = (params.get('sort') ?? 'Submitted:desc').split(':');
  return {
    status: (params.get('status') as RequestStatus | null) ?? '',
    search: params.get('q') ?? '',
    sortBy: sortBy as RequestSortField,
    descending: direction === 'desc',
    page: Math.max(1, Number(params.get('page') ?? 1) || 1),
    pageSize: PAGE_SIZE,
  };
}

export function AdminRequestsPage() {
  const [params, setParams] = useSearchParams();
  const query = readQuery(params);
  const { data, isPending, isFetching, error } = useAdminRequests(query);
  const [searchText, setSearchText] = useState(query.search ?? '');
  const [syncedSearch, setSyncedSearch] = useState(query.search ?? '');

  // Keep the search box in step when the URL changes (e.g. browser back/forward).
  if ((query.search ?? '') !== syncedSearch) {
    setSyncedSearch(query.search ?? '');
    setSearchText(query.search ?? '');
  }

  const update = (changes: Record<string, string | null>) => {
    const next = new URLSearchParams(params);
    for (const [key, value] of Object.entries(changes)) {
      if (value) next.set(key, value);
      else next.delete(key);
    }
    if (!('page' in changes)) next.delete('page');
    setParams(next);
  };

  const onSearch = (event: FormEvent) => {
    event.preventDefault();
    update({ q: searchText.trim() || null });
  };

  const sortValue = `${query.sortBy}:${query.descending ? 'desc' : 'asc'}`;

  return (
    <>
      <PageHeading title="All requests" caption="Administration">
        All requests
      </PageHeading>

      <section aria-label="Filter requests" className="card mb-6">
        <div className="grid gap-4 md:grid-cols-[1fr_auto_auto] md:items-end">
          <form role="search" onSubmit={onSearch}>
            <label htmlFor="search" className="mb-1 block font-semibold">
              Search
            </label>
            <p id="search-hint" className="mb-2 text-sm text-nhs-secondary">
              Reference, requester, cost code or location
            </p>
            <div className="flex">
              <input
                id="search"
                type="search"
                value={searchText}
                onChange={(e) => setSearchText(e.target.value)}
                aria-describedby="search-hint"
                className="field-input"
              />
              <button type="submit" className="ml-2 shrink-0 rounded bg-nhs-blue px-4 font-semibold text-white hover:bg-nhs-dark-blue">
                Search
              </button>
            </div>
          </form>
          <div>
            <label htmlFor="status" className="mb-1 block font-semibold">
              Status
            </label>
            <select id="status" className="field-input" value={query.status} onChange={(e) => update({ status: e.target.value || null })}>
              {statuses.map((s) => (
                <option key={s} value={s}>
                  {s || 'All statuses'}
                </option>
              ))}
            </select>
          </div>
          <div>
            <label htmlFor="sort" className="mb-1 block font-semibold">
              Sort by
            </label>
            <select id="sort" className="field-input" value={sortValue} onChange={(e) => update({ sort: e.target.value === 'Submitted:desc' ? null : e.target.value })}>
              {sorts.map((s) => (
                <option key={s.value} value={s.value}>
                  {s.label}
                </option>
              ))}
            </select>
          </div>
        </div>
      </section>

      {isPending && <LoadingPanel label="Loading requests" />}
      {error && <ErrorPanel error={error} />}
      {data && (
        <div aria-busy={isFetching}>
          <p className="mb-3 text-nhs-secondary" role="status" aria-live="polite">
            {data.totalCount === 0
              ? 'No requests match these filters.'
              : `Showing ${(data.page - 1) * data.pageSize + 1}–${(data.page - 1) * data.pageSize + data.items.length} of ${data.totalCount} requests`}
          </p>
          {data.items.length > 0 && (
            <RequestsTable requests={data.items} detailPath={(id) => `/admin/requests/${id}`} caption="All clinical space requests" showRequester />
          )}
          {data.totalPages > 1 && (
            <nav aria-label="Pagination" className="mt-4 flex items-center justify-between">
              <button
                type="button"
                className="btn-secondary"
                disabled={data.page <= 1}
                onClick={() => update({ page: String(data.page - 1) })}
              >
                ‹ Previous
              </button>
              <span>
                Page {data.page} of {data.totalPages}
              </span>
              <button
                type="button"
                className="btn-secondary"
                disabled={data.page >= data.totalPages}
                onClick={() => update({ page: String(data.page + 1) })}
              >
                Next ›
              </button>
            </nav>
          )}
        </div>
      )}
    </>
  );
}
