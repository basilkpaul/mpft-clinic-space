import { ApiError, errorMessage } from '../api/client';

export function ErrorPanel({ error, title }: { error: unknown; title?: string }) {
  const heading =
    title ?? (error instanceof ApiError && error.status === 404 ? 'Page not found' : 'Sorry, there is a problem');
  return (
    <div role="alert" className="card border-l-8 border-l-nhs-red">
      <h2 className="text-xl font-bold">{heading}</h2>
      <p className="mt-2">{errorMessage(error)}</p>
    </div>
  );
}
