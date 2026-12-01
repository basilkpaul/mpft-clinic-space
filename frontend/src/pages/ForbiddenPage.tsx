import { Link } from 'react-router';
import { PageHeading } from '../components/PageHeading';

export function ForbiddenPage() {
  return (
    <div className="max-w-2xl">
      <PageHeading title="Access denied">You do not have access to this page</PageHeading>
      <p className="mb-4">Your account does not have permission to view this page.</p>
      <Link to="/" className="link">Go to your home page</Link>
    </div>
  );
}
