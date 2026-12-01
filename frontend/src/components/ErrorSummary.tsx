import { useEffect, useRef } from 'react';

export interface SummaryError {
  field: string;
  message: string;
}

/**
 * GOV.UK / NHS-style error summary: listed at the top of the form, focused on submit,
 * with links that move focus to the field in error.
 */
export function ErrorSummary({ errors, focusKey }: { errors: SummaryError[]; focusKey: number }) {
  const ref = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (errors.length > 0) ref.current?.focus();
    // Re-focus each time the user submits with errors.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [focusKey]);

  if (errors.length === 0) return null;

  return (
    <div ref={ref} tabIndex={-1} role="alert" aria-labelledby="error-summary-title" className="mb-6 border-4 border-nhs-red bg-white p-5">
      <h2 id="error-summary-title" className="text-xl font-bold">
        There is a problem
      </h2>
      <ul className="mt-3 list-none space-y-1">
        {errors.map((e) => (
          <li key={`${e.field}-${e.message}`}>
            <a
              href={`#${e.field}`}
              className="font-semibold text-nhs-red underline"
              onClick={(event) => {
                event.preventDefault();
                const target = document.getElementById(e.field) ?? document.querySelector<HTMLElement>(`[name="${e.field}"]`);
                target?.focus();
                target?.scrollIntoView({ block: 'center' });
              }}
            >
              {e.message}
            </a>
          </li>
        ))}
      </ul>
    </div>
  );
}
