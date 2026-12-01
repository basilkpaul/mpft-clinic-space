import { Link, useParams } from 'react-router';
import { useRequest } from '../api/hooks';
import { ErrorPanel } from '../components/ErrorPanel';
import { LoadingPanel } from '../components/LoadingPanel';
import { PageHeading } from '../components/PageHeading';
import { RequestDetails } from '../components/RequestDetails';

export function RequestDetailPage() {
  const id = Number(useParams().id);
  const { data, isPending, error } = useRequest(id);

  return (
    <div className="max-w-4xl">
      <Link to="/requests" className="link mb-4 inline-block">
        ‹ Back to my requests
      </Link>
      {isPending && <LoadingPanel label="Loading request" />}
      {error && <ErrorPanel error={error} />}
      {data && (
        <>
          <PageHeading title={data.reference} caption="Clinical space request">
            {data.reference}
          </PageHeading>
          <RequestDetails request={data} />
        </>
      )}
    </div>
  );
}
