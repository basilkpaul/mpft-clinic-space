import type { RequestStatus } from '../api/types';

const styles: Record<RequestStatus, string> = {
  Submitted: 'bg-[#fff9c4] text-[#594d00] border-[#ffeb3b]',
  Accepted: 'bg-[#cce5d8] text-[#00401e] border-[#80bf9d]',
  Rejected: 'bg-[#f7d4d1] text-[#6b140e] border-[#ea938d]',
};

const labels: Record<RequestStatus, string> = {
  Submitted: 'Submitted',
  Accepted: 'Accepted',
  Rejected: 'Rejected',
};

/** Status is conveyed by text as well as colour (WCAG 1.4.1). */
export function StatusTag({ status }: { status: RequestStatus }) {
  return (
    <strong className={`inline-block border px-2 py-0.5 text-sm font-semibold ${styles[status]}`}>{labels[status]}</strong>
  );
}
