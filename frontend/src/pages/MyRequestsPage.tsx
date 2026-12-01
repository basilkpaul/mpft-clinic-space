import { Link, useLocation } from 'react-router';
import { useMyRequests } from '../api/hooks';
import { Banner } from '../components/Banner';
import { ErrorPanel } from '../components/ErrorPanel';
import { LoadingPanel } from '../components/LoadingPanel';
import { PageHeading } from '../components/PageHeading';
import { RequestsTable } from '../components/RequestsTable';

export function MyRequestsPage() {
  const { data, isPending, error } = useMyRequests();
  const location = useLocation();
  const created = location.state as { createdReference?: string; createdId?: number } | null;

  return (
    <>
      <div className="flex flex-wrap items-start justify-between gap-4">
        <PageHeading title="My requests">My requests</PageHeading>
        <Link to="/requests/new" className="btn-primary">
          New request
        </Link>
      </div>

      {created?.createdReference && (
        <Banner tone="success" title="Request submitted" focus>
          Your request{' '}
          <Link to={`/requests/${created.createdId}`} className="link font-semibold">
            {created.createdReference}
          </Link>{' '}
          has been submitted. You will receive an email when it has been accepted or rejected.
        </Banner>
      )}

      {isPending && <LoadingPanel label="Loading your requests" />}
      {error && <ErrorPanel error={error} />}
      {data &&
        (data.length === 0 ? (
          <div className="card">
            <p>You have not made any requests yet.</p>
            <Link to="/requests/new" className="link mt-2 inline-block font-semibold">
              Request a clinical space
            </Link>
          </div>
        ) : (
          <RequestsTable requests={data} detailPath={(id) => `/requests/${id}`} caption="Your clinical space requests, newest first" />
        ))}
    </>
  );
}
