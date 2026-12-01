import { useEffect, type ReactNode } from 'react';

/** Page title + document title, so screen reader and tab users know where they are. */
export function PageHeading({ children, caption, title }: { children: ReactNode; caption?: string; title: string }) {
  useEffect(() => {
    document.title = `${title} – MPFT Clinic Space`;
  }, [title]);

  return (
    <div className="mb-6">
      {caption && <span className="mb-1 block text-lg text-nhs-secondary">{caption}</span>}
      <h1 className="text-3xl font-bold sm:text-4xl">{children}</h1>
    </div>
  );
}
