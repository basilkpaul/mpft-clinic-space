export function LoadingPanel({ label = 'Loading' }: { label?: string }) {
  return (
    <div role="status" aria-live="polite" className="flex items-center gap-3 py-10 text-nhs-secondary">
      <span className="size-5 animate-spin rounded-full border-4 border-nhs-grey-4 border-t-nhs-blue" aria-hidden="true" />
      <span>{label}…</span>
    </div>
  );
}
