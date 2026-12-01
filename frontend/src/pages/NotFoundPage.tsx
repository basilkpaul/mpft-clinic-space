import { Link } from 'react-router';
import { PageHeading } from '../components/PageHeading';

export function NotFoundPage() {
  return (
    <div className="max-w-2xl">
      <PageHeading title="Page not found">Page not found</PageHeading>
      <p className="mb-4">If you typed the web address, check it is correct.</p>
      <Link to="/" className="link">Go to your home page</Link>
    </div>
  );
}
